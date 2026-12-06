using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Query.Models
{

    internal sealed class NavMeshPath : IDisposable
    {
        private Vector3[]? _corners;
        private readonly int _count;

        internal NavMeshPath(Vector3[] corners, int count)
        {
            ArgumentNullException.ThrowIfNull(corners);

            if (count < 0 || count > corners.Length)
                throw new ArgumentOutOfRangeException(nameof(count));

            _corners = corners;
            _count = count;
        }

        public int Count
        {
            get
            {
                ThrowIfDisposed();
                return _count;
            }
        }

        public ReadOnlySpan<Vector3> Corners
        {
            get
            {
                return GetBuffer().AsSpan(0, _count);
            }
        }

        public void Dispose()
        {
            Vector3[]? corners = Interlocked.Exchange(ref _corners, null);

            if (corners is not null)
                ArrayPool<Vector3>.Shared.Return(corners);
        }

        private Vector3[] GetBuffer()
        {
            return _corners ?? throw new ObjectDisposedException(nameof(NavMeshPath));
        }

        private void ThrowIfDisposed()
        {
            if (_corners is null)
                throw new ObjectDisposedException(nameof(NavMeshPath));
        }
    }
}
