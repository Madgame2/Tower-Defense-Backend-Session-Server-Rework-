using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Query.PortalBuilder.Models
{
    internal sealed class NavMeshPortalSequence : IDisposable
    {
        private NavMeshPortal[] _portals;

        public int Count { get; }

        public ReadOnlySpan<NavMeshPortal> Portals
        {
            get
            {
                if (_portals == null)
                    throw new ObjectDisposedException(
                        nameof(NavMeshPortalSequence));

                return _portals.AsSpan(0, Count);
            }
        }

        public NavMeshPortalSequence(
            NavMeshPortal[] portals,
            int count)
        {
            _portals = portals
                ?? throw new ArgumentNullException(nameof(portals));

            Count = count;
        }

        public void Dispose()
        {
            NavMeshPortal[] portals = _portals;
            _portals = null;

            if (portals != null && portals.Length > 0)
            {
                ArrayPool<NavMeshPortal>.Shared.Return(portals);
            }
        }
    }
}
