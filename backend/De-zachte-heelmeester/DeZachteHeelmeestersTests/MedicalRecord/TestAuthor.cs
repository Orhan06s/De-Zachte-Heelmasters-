namespace DeZachteHeelmeestersTests.MedicalRecord;

/// <summary>
/// A user that places an event or a reaction in a medical record: the UserId, the name and the role at the moment of placing.
/// </summary>
public sealed record TestAuthor(string UserId, string Name, string Role);
