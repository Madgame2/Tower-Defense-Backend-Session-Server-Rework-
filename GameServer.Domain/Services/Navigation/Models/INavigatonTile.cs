using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Domain.Services.Navigation.Models
{
    public interface INavigatonTile
    {
        void GetPath(Vector3 from, Vector3 to, Span<Vector3> result, out int count);
    }
}
