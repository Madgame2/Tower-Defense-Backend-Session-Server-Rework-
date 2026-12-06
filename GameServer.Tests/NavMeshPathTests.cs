using GameServer.Navigation.NavigationMesh.Query.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Tests
{
    public sealed class NavMeshPathTests
    {
        [Fact]
        public void Constructor_StoresCorners()
        {
            Vector3[] expected =
            {
            new(1f, 0f, 1f),
            new(5f, 2f, 3f),
            new(10f, 0f, 10f)
        };

            using NavMeshPath path = CreatePath(expected);

            Assert.Equal(3, path.Count);
            Assert.Equal(expected, path.Corners.ToArray());
        }

        [Fact]
        public void Constructor_ExposesOnlySpecifiedCount()
        {
            Vector3[] buffer = ArrayPool<Vector3>.Shared.Rent(5);

            buffer[0] = new Vector3(1f, 0f, 1f);
            buffer[1] = new Vector3(2f, 0f, 2f);
            buffer[2] = new Vector3(3f, 0f, 3f);

            using NavMeshPath path = new NavMeshPath(buffer, 2);

            Assert.Equal(2, path.Count);
            Assert.Equal(2, path.Corners.Length);
        }

        [Fact]
        public void Dispose_CanBeCalledMultipleTimes()
        {
            NavMeshPath path = CreatePath(new Vector3(1f, 0f, 1f), new Vector3(2f, 0f, 2f));

            path.Dispose();
            path.Dispose();

            Assert.Throws<ObjectDisposedException>(() => _ = path.Count);
        }

        [Fact]
        public void Corners_AfterDispose_Throws()
        {
            NavMeshPath path = CreatePath(new Vector3(1f, 0f, 1f));

            path.Dispose();

            Assert.Throws<ObjectDisposedException>(() => _ = path.Corners);
        }

        [Fact]
        public void Constructor_NullBuffer_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new NavMeshPath(null!, 0));
        }

        [Fact]
        public void Constructor_NegativeCount_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new NavMeshPath(new Vector3[2], -1));
        }

        [Fact]
        public void Constructor_CountGreaterThanBufferLength_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new NavMeshPath(new Vector3[2], 3));
        }

        private static NavMeshPath CreatePath(params Vector3[] source)
        {
            Vector3[] buffer = ArrayPool<Vector3>.Shared.Rent(Math.Max(1, source.Length));
            Array.Copy(source, buffer, source.Length);

            return new NavMeshPath(buffer, source.Length);
        }
    }
}
