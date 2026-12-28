using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using WorldServer.networking;
using WorldServer.utils;

namespace WorldServer.core.connection
{
    #region Tokens

    public sealed class SendToken
    {
        public readonly int BufferOffset;

        public int BytesAvailable;
        public int BytesSent;
        public byte[] Data;

        public SendToken(int offset)
        {
            BufferOffset = offset;
            Data = new byte[0x100000];
        }

        public void Reset()
        {
            BytesAvailable = 0;
            BytesSent = 0;
        }
    }

    public sealed class ReceiveToken
    {
        public const int PrefixLength = 5;

        public readonly int BufferOffset;

        public int BytesRead;
        public byte[] PacketBytes;
        public int PacketLength;

        public ReceiveToken(int offset)
        {
            BufferOffset = offset;
            PacketBytes = new byte[ConnectionListener.BUFFER_SIZE];
            PacketLength = PrefixLength;
        }

        public byte[] GetPacketBody()
        {
            if (BytesRead < PrefixLength)
                throw new Exception("Packet prefix not read yet.");

            var packetBody = new byte[PacketLength - PrefixLength];
            Array.Copy(PacketBytes, PrefixLength, packetBody, 0, packetBody.Length);
            return packetBody;
        }

        public MessageId GetPacketId()
        {
            if (BytesRead < PrefixLength)
                throw new Exception("Packet id not read yet.");
            return (MessageId)PacketBytes[4];
        }

        public void Reset()
        {
            PacketLength = PrefixLength;
            BytesRead = 0;
        }
    }

    public enum SendState
    {
        Awaiting,
        Ready,
        Sending
    }

    #endregion Tokens

    public sealed class ConnectionListener
    {
        public const int BUFFER_SIZE = ushort.MaxValue * 3;
        private const int BACKLOG = 100;
        private const int MAX_SIMULTANEOUS_ACCEPT_OPS = 10;
        private const int OPS_TO_PRE_ALLOCATE = 2;

        private GameServer GameServer;
        private BufferManager BuffManager;
        private ClientPool ClientPool;
        private SocketAsyncEventArgsPool EventArgsPoolAccept;
        private Semaphore MaxConnectionsEnforcer;

        public ConnectionListener(GameServer gameServer)
        {
            GameServer = gameServer;

            // behind the world proxy: its own port, on this PC only
            var info = GameServer.Configuration.serverInfo;
            BehindProxy = info.listenPort > 0;
            Port = BehindProxy ? info.listenPort : info.port;
            MaxConnections = GameServer.Configuration.serverSettings.maxConnections;

            BuffManager = new BufferManager((MaxConnections + 1) * BUFFER_SIZE * OPS_TO_PRE_ALLOCATE, BUFFER_SIZE);
            EventArgsPoolAccept = new SocketAsyncEventArgsPool(MAX_SIMULTANEOUS_ACCEPT_OPS);
            ClientPool = new ClientPool(MaxConnections + 1);
            MaxConnectionsEnforcer = new Semaphore(MaxConnections, MaxConnections);
        }

        private Socket ListenSocket { get; set; }
        private int MaxConnections { get; }
        private int Port { get; }
        public bool BehindProxy { get; }

        public void Initialize()
        {
            BuffManager.InitBuffer();

            for (var i = 0; i < MAX_SIMULTANEOUS_ACCEPT_OPS; i++)
                EventArgsPoolAccept.Push(CreateNewAcceptEventArgs());

            for (var i = 0; i < MaxConnections + 1; i++)
            {
                var send = CreateNewSendEventArgs();
                var receive = CreateNewReceiveEventArgs();
                ClientPool.Push(new Client(this, GameServer, send, receive));
            }
        }

        public void Start()
        {
            var localEndPoint = new IPEndPoint(BehindProxy ? IPAddress.Loopback : IPAddress.Any, Port);
            ListenSocket = new Socket(localEndPoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            ListenSocket.Bind(localEndPoint);
            ListenSocket.Listen(BACKLOG);

            StartAccept();
        }

        private void AcceptEventArg_Completed(object sender, SocketAsyncEventArgs e) => ProcessAccept(e);

        private SocketAsyncEventArgs CreateNewAcceptEventArgs()
        {
            var acceptEventArg = new SocketAsyncEventArgs();
            acceptEventArg.Completed += AcceptEventArg_Completed;
            return acceptEventArg;
        }

        private SocketAsyncEventArgs CreateNewReceiveEventArgs()
        {
            var eventArgs = new SocketAsyncEventArgs();
            BuffManager.SetBuffer(eventArgs);
            eventArgs.UserToken = new ReceiveToken(eventArgs.Offset);
            return eventArgs;
        }

        private SocketAsyncEventArgs CreateNewSendEventArgs()
        {
            var eventArgs = new SocketAsyncEventArgs();
            BuffManager.SetBuffer(eventArgs);
            eventArgs.UserToken = new SendToken(eventArgs.Offset);
            return eventArgs;
        }

        private void HandleBadAccept(SocketAsyncEventArgs acceptEventArgs)
        {
            acceptEventArgs.AcceptSocket?.Close();
            acceptEventArgs.AcceptSocket = null;
            EventArgsPoolAccept.Push(acceptEventArgs);
            // no client came of it, so its place is free again
            MaxConnectionsEnforcer.Release();
        }

        public void Disable()
        {
            Console.WriteLine("[ConnectionListener] Disabled");
            try
            {
                ListenSocket.Shutdown(SocketShutdown.Both);
            }
            catch (Exception e)
            {
                if (!(e is SocketException se) || se.SocketErrorCode != SocketError.NotConnected)
                    StaticLogger.Instance.Error(e);
            }
            ListenSocket.Close();
        }

        private void ProcessAccept(SocketAsyncEventArgs acceptEventArgs)
        {
            if (acceptEventArgs.SocketError != SocketError.Success)
            {
                HandleBadAccept(acceptEventArgs);
                StartAccept();
                return;
            }

            acceptEventArgs.AcceptSocket.NoDelay = true;
            ClientPool.Pop().SetSocket(acceptEventArgs.AcceptSocket);

            acceptEventArgs.AcceptSocket = null;
            EventArgsPoolAccept.Push(acceptEventArgs);

            StartAccept();
        }

        private void StartAccept()
        {
            SocketAsyncEventArgs acceptEventArg;

            if (EventArgsPoolAccept.Count > 1)
                try
                {
                    acceptEventArg = EventArgsPoolAccept.Pop();
                }
                catch
                {
                    acceptEventArg = CreateNewAcceptEventArgs();
                }
            else
                acceptEventArg = CreateNewAcceptEventArgs();

            _ = MaxConnectionsEnforcer.WaitOne();

            try
            {
                var willRaiseEvent = ListenSocket.AcceptAsync(acceptEventArg);
                if (!willRaiseEvent)
                    ProcessAccept(acceptEventArg);
            }
            catch (ObjectDisposedException)
            {
                // the server is closing (Disable)
            }
            catch (Exception e)
            {
                StaticLogger.Instance.Error($"No longer accepting connections: {e}");
            }
        }

        #region Disconnect - Shutdown

        public void Disconnect(Client client)
        {
            try
            {
                client.Socket.Shutdown(SocketShutdown.Both);
            }
            catch (Exception e)
            {
                // not only SocketExceptions (an already closed socket throws ObjectDisposedException):
                // logging se.Message for those threw here, on a socket thread, which ended the server
                var se = e as SocketException;
                if (se == null || se.SocketErrorCode != SocketError.NotConnected)
                    StaticLogger.Instance.Error($"{e.Message} {e.StackTrace}");
            }

            client.Socket?.Close();
            try
            {
                client.Reset();
            }
            catch (Exception e)
            {
                // still give the client back to the pool below, or each failure costs a connection slot
                StaticLogger.Instance.Error($"Resetting a disconnected client failed: {e}");
            }

            // Back into the pool a little later: the old socket's last send or receive can still be
            // completing on another thread, and a new connection given this client meanwhile was
            // cut off by it, or ended the server (seen when several players dropped at once).
            _ = Task.Delay(ReuseDelayMs).ContinueWith(_ => Reuse(client));
        }

        private const int ReuseDelayMs = 2000;

        private void Reuse(Client client)
        {
            ClientPool.Push(client);

            try
            {
                MaxConnectionsEnforcer.Release();
            }
            catch (SemaphoreFullException e)
            {
                // This should happen only on server restart
                // If it doesn't need to handle the problem somwhere else
                StaticLogger.Instance.Error($"MaxConnectionsEnforcer.Release(): {e.StackTrace}");
            }
        }

        public void Shutdown()
        {
            foreach (var client in GameServer.ConnectionManager.Clients)
                client.Key.Disconnect("Shutdown Server");

            while (EventArgsPoolAccept.Count > 0)
            {
                var eventArgs = EventArgsPoolAccept.Pop();
                eventArgs.Dispose();
            }

            while (ClientPool.Count > 0)
            {
                var client = ClientPool.Pop();
                client.Disconnect("Shutdown Server");
            }
        }

        #endregion Disconnect - Shutdown
    }
}
