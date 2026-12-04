namespace NuvTools.Notification.Realtime.Azure.SignalR;

/// <summary>
/// The SignalR client method name a message type is sent on: "Consume_{TypeName}". The client package
/// (<c>NuvTools.Notification.Realtime.Azure.SignalR.Client</c>) listens on the same name, so the sender and the
/// receiver must use message types with the same name.
/// </summary>
internal static class SignalRMethodName
{
    public static string For<T>() => $"Consume_{typeof(T).Name}";
}
