using GameServer.Domain.Services.Navigation.DTO;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Domain.Services.Navigation.Models
{
    public interface INavigatonTile
    {
        void GetPath(Vector3 from, Vector3 to, Span<Vector3> result, out int count);
        void GetReachablePortals(Vector3 fromPoint, Span<AvilablePortalInNavTile> result, out int count);
    }
}
