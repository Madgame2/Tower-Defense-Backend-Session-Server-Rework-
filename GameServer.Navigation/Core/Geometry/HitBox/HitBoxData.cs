using GameServer.Navigation.Core.Geometry.HitBox.Meta;
using GameServer.Navigation.Core.Geometry.HitBox.Models;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace GameServer.Navigation.Core.Geometry.HitBox
{
    [StructLayout(LayoutKind.Explicit)]
    public struct HitBoxData
    {
        [FieldOffset(0)]
        public HitBoxType hitBoxType;

        [FieldOffset(1)]
        public CapsuleHitBox CapsuleHitBox;
    }
}
