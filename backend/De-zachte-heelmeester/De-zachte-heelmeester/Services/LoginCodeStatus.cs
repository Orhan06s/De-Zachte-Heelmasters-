namespace De_zachte_heelmeester.Services;

public enum LoginCodeStatus
{
    // The code is correct, the user may log in
    Success,

    // The code is wrong, the user can try again
    WrongCode,

    // The code is older than 5 minutes
    Expired,

    // There is no usable code: none sent, already used, or too many wrong tries
    Invalid
}