using Microsoft.AspNetCore.Http;
using System;
using System.Text;

namespace App
{
    public static class ResponseHelper
    {
        public static void InternalServerError(this HttpResponse httpResponse, string error) => Send(httpResponse, null, "<Error>Internal Server Error</Error>", 500);

        public static void CreateError(this HttpResponse httpResponse, string error) => Send(httpResponse, "application/xml", $"<Error>{error}</Error>", 404);

        public static void CreateFatalError(this HttpResponse httpResponse, string error) => Send(httpResponse, "application/xml", $"<FatalError>{error}</FatalError>", 404);

        public static void CreateSuccess(this HttpResponse httpResponse) => Send(httpResponse, "text/plain", "<Success/>");

        public static void CreateText(this HttpResponse httpResponse, string text) => Send(httpResponse, "text/plain", text);

        public static void CreateXml(this HttpResponse httpResponse, string xml) => Send(httpResponse, "application/xml", xml);

        private static void Send(HttpResponse httpResponse, string contentType, string text, int status = 200)
        {
            httpResponse.StatusCode = status;
            if (contentType != null)
                httpResponse.ContentType = contentType;
            CreateBytes(httpResponse, Encoding.UTF8.GetBytes(text));
        }

        // Not awaited by the actions (they return void): the bytes are in the response by the time
        // this comes back, and only sending them on is waited for. Nothing waits for an error either,
        // and one let out of here would end the whole server.
        public static async void CreateBytes(this HttpResponse httpResponse, byte[] bytes)
        {
            try
            {
                await httpResponse.Body.WriteAsync(bytes);
            }
            catch (Exception e)
            {
                NLog.LogManager.GetCurrentClassLogger().Warn($"A response wasn't sent: {e.Message}");
            }
        }
    }
}
