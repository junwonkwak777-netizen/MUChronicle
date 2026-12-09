using System;
using MUPrototype.Battle.Core;
using UnityEngine;

namespace MUPrototype.Battle.Runtime
{
    public enum WeakPointType { Arm, Side, Core }
    public enum WeakPointExposureState { Appearing, Active, Selected, Consumed, Expired, Hiding }
    public enum WeakPointOverflowPolicy { ExpireOldest, RejectNewest }

    [Serializable]
    public sealed class ActiveWeakPointExposure
    {
        public string instanceId;
        public string targetId;
        public string weakPointId;
        public string displayName;
        public ReactionType sourceReaction;
        public WeakPointType weakPointType;
        public Transform worldAnchor;
        public int remainingTurns;
        public float damageMultiplier;
        public float breakMultiplier;
        public bool isTargetable;
        public bool isSelected;
        public int createdOrder;
        public int stackCount;
        public WeakPointExposureState state;
    }
}
