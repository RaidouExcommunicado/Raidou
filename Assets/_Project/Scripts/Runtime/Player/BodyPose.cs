namespace Raidou.Player
{
    /// <summary>What a body is doing. The values must match the "pose" conditions in Player.controller.</summary>
    public enum BodyPose
    {
        Move, Crouch, Slide, Air, Climb, Hang, Push, Pull, Swing, Down,
        /// <summary>Kneels at an edge and holds out both hands.</summary>
        Reach,
        /// <summary>Stands on tiptoe with the arms up.</summary>
        ReachUp,
        /// <summary>Crouches with the hands folded into a step.</summary>
        OfferStep,
        /// <summary>Throws the arms up to lift someone.</summary>
        Lift,
        Sit
    }
}
