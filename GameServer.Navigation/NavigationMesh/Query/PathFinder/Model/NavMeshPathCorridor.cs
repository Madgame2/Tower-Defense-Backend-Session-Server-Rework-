using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Query.PathFinder.Model
{
    internal sealed class NavMeshPathCorridor : INavMeshPathCorridor, IDisposable
    {
        private int[] _triangles;
        private NavMeshTransition[] _transitions;

        public int TriangleCount { get; }

        public int TransitionCount { get; }

        public ReadOnlySpan<int> Triangles
        {
            get
            {
                ThrowIfDisposed();

                return _triangles.AsSpan(0, TriangleCount);
            }
        }


        public ReadOnlySpan<NavMeshTransition> Transitions
        {
            get
            {
                ThrowIfDisposed();

                return _transitions.AsSpan(0, TransitionCount);
            }
        }

        public NavMeshPathCorridor(
        int[] triangles,
        int triangleCount,
        NavMeshTransition[] transitions,
        int transitionCount)
        {
            _triangles = triangles
                ?? throw new ArgumentNullException(nameof(triangles));

            _transitions = transitions
                ?? throw new ArgumentNullException(nameof(transitions));

            TriangleCount = triangleCount;
            TransitionCount = transitionCount;
        }

        private void ThrowIfDisposed()
        {
            if (_triangles == null)
            {
                throw new ObjectDisposedException(
                    nameof(NavMeshPathCorridor));
            }
        }

        public void Dispose()
        {
            int[] triangles = _triangles;
            NavMeshTransition[] transitions = _transitions;

            _triangles = null;
            _transitions = null;

            if (triangles != null && triangles.Length > 0)
            {
                ArrayPool<int>.Shared.Return(triangles);
            }

            if (transitions != null && transitions.Length > 0)
            {
                ArrayPool<NavMeshTransition>.Shared.Return(transitions);
            }
        }


        public struct NavMeshTransition
        {
            public int TriangleA;
            public byte EdgeA;

            public int TriangleB;
            public byte EdgeB;

            public NavMeshTransition(
                int triangleA,
                byte edgeA,
                int triangleB,
                byte edgeB)
            {
                TriangleA = triangleA;
                EdgeA = edgeA;

                TriangleB = triangleB;
                EdgeB = edgeB;
            }
        }
    }
}
