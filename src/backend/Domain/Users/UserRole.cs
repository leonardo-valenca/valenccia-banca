namespace Domain.Users
{
    // Starts at 1 so a request that leaves the role out fails validation instead of defaulting to
    // Administrator.
    public enum UserRole
    {
        Administrator = 1,
        Attendant = 2
    }
}
