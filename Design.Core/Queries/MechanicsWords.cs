namespace Design.Core.Queries;

// ADR-0807 item 7 (row S3.2, TASK-1626): the words of GetMotors, GetSprings and GetTransmissions. No word is "good": these queries do not know the motion.
public static class MechanicsWords
{
    // The two words of Word. Depends: the values that a calculation needs are there, and the answer depends on the motion.
    public const string NotVerified = "not-verified";
    public const string Depends = "depends";

    // The words of Reasons that give the word "not-verified".
    public const string NoExactModel = "the sheet names no exact model";
    public const string NoVoltage = "the sheet has no voltage with its blocked effort, blocked current, free speed and free current";
    public const string NoCurve = "the sheet of the stepper has no curve of its torque at each speed";
    public const string NoRatedTorque = "the sheet has no rated torque";
    public const string NeedsLead = "a motor turns, and no transmission moves this slider";
    public const string NoStiffness = "the sheet has no stiffness for this kind of joint";
    public const string NoEfficiency = "the sheet has no efficiency";
    public const string NoBackEfficiency = "the sheet has no efficiency from the driven side";
    public const string NoPlay = "the sheet has no play for this kind of joint";
    public const string Waiting = "the joint waits";

    // ADR-0812 item 3 (row S5.5, TASK-1634): the motor has the identifier of an electric part that the project does not hold now.
    public const string ComponentRemoved = "the component of the motor is removed";
    public const string Unconfirmed = "a value is not confirmed";

    // The words of Reasons that do not change the word.
    public const string Supposed = "a value is only supposed";
    public const string NoSides = "a value has no low side or no high side";
}
