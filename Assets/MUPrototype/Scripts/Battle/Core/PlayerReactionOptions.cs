using System;

namespace MUPrototype.Battle.Core
{
    [Flags]
    public enum PlayerReactionOptions
    {
        None = 0,
        Guard = 1 << 0,
        Dodge = 1 << 1,
        Parry = 1 << 2
    }
}
