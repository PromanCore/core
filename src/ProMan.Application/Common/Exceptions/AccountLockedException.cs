namespace ProMan.Application.Common.Exceptions;

public class AccountLockedException : Exception
{
    public int LockoutMinutesRemaining { get; }

    public AccountLockedException(int lockoutMinutesRemaining)
        : base(
            $"Account temporarily locked due to multiple failed login attempts. Please try again after {lockoutMinutesRemaining} minutes or reset your password")
    {
        LockoutMinutesRemaining = lockoutMinutesRemaining;
    }
}
