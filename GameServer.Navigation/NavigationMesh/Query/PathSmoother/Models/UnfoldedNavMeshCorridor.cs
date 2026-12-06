using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Query.PathSmoother.Models
{

    internal sealed class UnfoldedNavMeshCorridor : IDisposable
    {
        private UnfoldedNavMeshTriangle[]? _triangles;
        private UnfoldedNavMeshPortal[]? _portals;

        private readonly int _triangleCount;
        private readonly int _portalCount;

        private readonly Vector2 _start2D;
        private readonly Vector2 _goal2D;

        private readonly Vector3 _start3D;
        private readonly Vector3 _goal3D;

        internal UnfoldedNavMeshCorridor(
            UnfoldedNavMeshTriangle[] triangles,
            int triangleCount,
            UnfoldedNavMeshPortal[] portals,
            int portalCount,
            Vector2 start2D,
            Vector2 goal2D,
            Vector3 start3D,
            Vector3 goal3D)
        {
            _triangles = triangles;
            _triangleCount = triangleCount;

            _portals = portals;
            _portalCount = portalCount;

            _start2D = start2D;
            _goal2D = goal2D;

            _start3D = start3D;
            _goal3D = goal3D;
        }

        public int TriangleCount
        {
            get
            {
                ThrowIfDisposed();
                return _triangleCount;
            }
        }

        public int PortalCount
        {
            get
            {
                ThrowIfDisposed();
                return _portalCount;
            }
        }

        public ReadOnlySpan<UnfoldedNavMeshTriangle> Triangles
        {
            get
            {
                return GetTriangles().AsSpan(0, _triangleCount);
            }
        }

        public ReadOnlySpan<UnfoldedNavMeshPortal> Portals
        {
            get
            {
                return GetPortals().AsSpan(0, _portalCount);
            }
        }

        public Vector2 Start2D
        {
            get
            {
                ThrowIfDisposed();
                return _start2D;
            }
        }

        public Vector2 Goal2D
        {
            get
            {
                ThrowIfDisposed();
                return _goal2D;
            }
        }

        public Vector3 Start3D
        {
            get
            {
                ThrowIfDisposed();
                return _start3D;
            }
        }

        public Vector3 Goal3D
        {
            get
            {
                ThrowIfDisposed();
                return _goal3D;
            }
        }

        public void Dispose()
        {
            UnfoldedNavMeshTriangle[]? triangles =
                Interlocked.Exchange(ref _triangles, null);

            UnfoldedNavMeshPortal[]? portals =
                Interlocked.Exchange(ref _portals, null);

            if (triangles is not null)
            {
                ArrayPool<UnfoldedNavMeshTriangle>.Shared.Return(triangles);
            }

            if (portals is not null)
            {
                ArrayPool<UnfoldedNavMeshPortal>.Shared.Return(portals);
            }
        }

        private UnfoldedNavMeshTriangle[] GetTriangles()
        {
            return _triangles
                ?? throw new ObjectDisposedException(nameof(UnfoldedNavMeshCorridor));
        }

        private UnfoldedNavMeshPortal[] GetPortals()
        {
            return _portals
                ?? throw new ObjectDisposedException(nameof(UnfoldedNavMeshCorridor));
        }

        private void ThrowIfDisposed()
        {
            if (_triangles is null || _portals is null)
            {
                throw new ObjectDisposedException(nameof(UnfoldedNavMeshCorridor));
            }
        }
    }
}
