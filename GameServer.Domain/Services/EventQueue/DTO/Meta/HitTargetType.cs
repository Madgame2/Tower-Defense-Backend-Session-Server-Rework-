using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Domain.Services.EventQueue.DTO.Meta
{
    public enum HitTargetType : byte
    {
        Static,
        GameObject,
        Entity
    }
}
