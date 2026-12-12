using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Domain.Services.Navigation.DTO
{
    public readonly struct AvilablePortalInNavTile
    {
        public readonly Vector2 NavTileCoardinate;
        public readonly int PortaIndex;
        public readonly float Coast;

        public AvilablePortalInNavTile(Vector2 coardinate, int portaIndex, float coast)
        {
            NavTileCoardinate = coardinate;
            PortaIndex = portaIndex;
            Coast = coast;
        }
    }
}
