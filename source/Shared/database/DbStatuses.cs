using System;

namespace Shared.database
{
    [Flags]
    public enum DbRegisterStatus
    {
        OK,
        UsedName,
    }

    [Flags]
    public enum DbLoginStatus
    {
        OK,
        AccountNotExists,
        InvalidCredentials,
        TooManyAttempts
    }

    [Flags]
    public enum DbCreateStatus
    {
        OK,
        ReachCharLimit,
        SkinUnavailable,
        Locked
    }

}
