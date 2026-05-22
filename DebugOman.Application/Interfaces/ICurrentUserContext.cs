namespace DebugOman.Application.Interfaces
{
    /// <summary>
    /// Resolves the authenticated user from the current HTTP request.
    /// </summary>
    public interface ICurrentUserContext
    {
        string UserId { get; }
        string UserName { get; }
        bool IsAuthenticated { get; }
    }
}
