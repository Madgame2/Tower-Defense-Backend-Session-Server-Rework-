using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization.Meta;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization.Models;
using GameServer.Navigation.Core.Geometry.HitBox;
using GameServer.Navigation.Core.Geometry.HitBox.Meta;
using GameServer.Navigation.Core.Geometry.HitBox.Models;
using GameServer.Navigation.Core.Input;
using System.Numerics;
using Xunit;

namespace GameServer.Tests
{

    public class TerrainRasterizationTests
    {
        [Fact]
        public void Rasterize_FlatTerrain_CreatesOneSpanPerColumn()
        {
            // Arrange
            const int size = 2;

            float[] heights =
            {
            0f, 0f, 0f,
            0f, 0f, 0f,
            0f, 0f, 0f
        };

            NavigationChunkData chunk = CreateChunk(
                size,
                heights);

            VoxelizationSettings settings = new(1f, 0.1f);


            // Act
            using Heightfield result =
                HeightfieldRasterizer.Rasterize(chunk, settings);

            // Assert
            Assert.Equal(2, result.Width);
            Assert.Equal(2, result.Depth);

            Assert.Equal(4, result.SpanCount);

            for (int i = 0; i < result.Width * result.Depth; i++)
            {
                HeightfieldColumn column = result.Columns[i];

                Assert.Equal(1, column.SpanCount);

                HeightfieldSpan span =
                    result.Spans[column.FirstSpan];

                Assert.Equal((ushort)0, span.Min);
                Assert.Equal((ushort)1, span.Max);
            }
        }

        [Fact]
        public void Rasterize_TerrainWithDifferentHeights_CreatesCorrectVerticalRanges()
        {
            // Arrange
            const int size = 1;

            float[] heights =
            {
            0f, 1f,
            0f, 1f
        };

            NavigationChunkData chunk = CreateChunk(
                size,
                heights);

            VoxelizationSettings settings = new(1f, 0.25f);

            // Act
            using Heightfield result =
                HeightfieldRasterizer.Rasterize(chunk, settings);

            // Assert
            Assert.Equal(1, result.Width);
            Assert.Equal(1, result.Depth);

            Assert.Equal(1, result.SpanCount);

            HeightfieldSpan span =
                result.Spans[result.Columns[0].FirstSpan];

            // Минимальная высота поверхности: 0.
            Assert.Equal((ushort)0, span.Min);

            // Максимальная высота поверхности: 1.
            // 1 / 0.25 = 4 voxel units.
            Assert.Equal((ushort)4, span.Max);
        }

        [Fact]
        public void Rasterize_FlatTerrain_CreatesSpanForEachColumn()
        {
            // Arrange
            const int size = 2;

            float[] heights =
            {
        0f, 0f, 0f,
        0f, 0f, 0f,
        0f, 0f, 0f
    };

            NavigationChunkData chunk = CreateChunk(size, heights);
            VoxelizationSettings settings = new(1f, 0.1f);

            // Act
            using Heightfield result =
                HeightfieldRasterizer.Rasterize(chunk, settings);

            // Assert
            Assert.Equal(2, result.Width);
            Assert.Equal(2, result.Depth);
            Assert.Equal(4, result.SpanCount);

            for (int i = 0; i < 4; i++)
            {
                Assert.Equal(1, result.Columns[i].SpanCount);

                HeightfieldSpan span =
                    result.Spans[result.Columns[i].FirstSpan];

                Assert.Equal((ushort)0, span.Min);
                Assert.Equal((ushort)1, span.Max);
            }
        }

        [Fact]
        public void Rasterize_TerrainWithDifferentColumnHeights_CreatesIndependentSpans()
        {
            // Arrange
            const int size = 2;

            float[] heights =
            {
        0f, 1f, 2f,
        0f, 1f, 2f,
        0f, 1f, 2f
    };

            NavigationChunkData chunk = CreateChunk(size, heights);
            VoxelizationSettings settings = new(1f, 0.1f);

            // Act
            using Heightfield result =
                HeightfieldRasterizer.Rasterize(chunk, settings);

            // Assert
            Assert.Equal(4, result.SpanCount);

            // Индексы колонок:
            // 0 1
            // 2 3

            ushort[] expectedMin =
            {
                0, 10,
                0, 10
            };

            ushort[] expectedMax =
            {
                10, 20,
                10, 20
            };

            for (int i = 0; i < 4; i++)
            {
                HeightfieldColumn column = result.Columns[i];

                Assert.Equal(1, column.SpanCount);

                HeightfieldSpan span =
                    result.Spans[column.FirstSpan];


                Assert.Equal(expectedMin[i], span.Min);
                Assert.Equal(expectedMax[i], span.Max);
            }
        }


        [Fact]
        public void Rasterize_TerrainWithSharpHeightDifference_PreservesTriangleSurface()
        {
            // Arrange
            const int size = 1;

            float[] heights =
            {
        0f, 10f,
        0f, 10f
    };

            NavigationChunkData chunk = CreateChunk(size, heights);
            VoxelizationSettings settings = new(1f, 0.1f);

            // Act
            using Heightfield result =
                HeightfieldRasterizer.Rasterize(chunk, settings);

            // Assert
            Assert.Equal(1, result.SpanCount);

            HeightfieldSpan span =
                result.Spans[result.Columns[0].FirstSpan];

            Assert.Equal((ushort)0, span.Min);
            Assert.Equal((ushort)100, span.Max);
        }

        [Fact]
        public void Rasterize_TerrainOnChunkBoundary_DoesNotLoseSpans()
        {
            // Arrange
            const int size = 1;

            float[] heights =
            {
        1f, 1f,
        1f, 1f
    };

            NavigationChunkData chunk = CreateChunk(size, heights);
            VoxelizationSettings settings = new(1f, 0.1f);

            // Act
            using Heightfield result =
                HeightfieldRasterizer.Rasterize(chunk, settings);

            // Assert
            Assert.Equal(1, result.SpanCount);
            Assert.Equal(1, result.Columns[0].SpanCount);

            HeightfieldSpan span =
                result.Spans[result.Columns[0].FirstSpan];

            Assert.Equal((ushort)0, span.Min);
            Assert.Equal((ushort)1, span.Max);
        }

        [Fact]
        public void Rasterize_CapsuleObstacle_CreatesSpan()
        {
            // Arrange
            const int size = 2;

            float[] heights = new float[9];

            NavigationObstacleData[] obstacles =
            {
        CreateCapsuleObstacle(
            new Vector3(0.5f, 1f, 0.5f),
            radius: 0.5f,
            height: 1f)
    };

            NavigationChunkData chunk =
                CreateChunk(size, heights, obstacles);

            VoxelizationSettings settings = new(1f, 0.1f);

            // Act
            using Heightfield result =
                HeightfieldRasterizer.Rasterize(chunk, settings);

            // Assert
            Assert.True(result.SpanCount > 0);
        }

        [Fact]
        public void Rasterize_CapsuleObstacle_CreatesCorrectVerticalRange()
        {
            // Arrange
            const int size = 2;

            float[] heights = new float[9];

            NavigationObstacleData[] obstacles =
            {
        CreateCapsuleObstacle(
            new Vector3(0.5f, 1f, 0.5f),
            radius: 0.5f,
            height: 1f)
    };

            NavigationChunkData chunk =
                CreateChunk(size, heights, obstacles);

            VoxelizationSettings settings = new(1f, 0.1f);

            // Act
            using Heightfield result =
                HeightfieldRasterizer.Rasterize(chunk, settings);

            // Assert
            bool foundCapsuleSpan = false;

            for (int i = 0; i < result.SpanCount; i++)
            {
                HeightfieldSpan span = result.Spans[i];

                if (span.Min == 0 && span.Max == 20)
                {
                    foundCapsuleSpan = true;
                    break;
                }
            }

            Assert.True(foundCapsuleSpan);
        }

        [Fact]
        public void Rasterize_FlatTerrain_ProducesUpwardNormal()
        {
            // Arrange
            const int size = 1;

            float[] heights =
            {
        0f, 0f,
        0f, 0f
    };

            NavigationChunkData chunk = CreateChunk(size, heights);
            VoxelizationSettings settings = new(1f, 0.1f);

            // Act
            using Heightfield result =
                HeightfieldRasterizer.Rasterize(chunk, settings);

            // Assert
            Assert.Equal(1, result.SpanCount);

            HeightfieldSpan span = result.Spans[0];

            AssertNormal(
                Vector3.UnitY,
                span.SurfaceNormal);
        }

        [Fact]
        public void Rasterize_SlopedTerrain_ProducesCorrectNormal()
        {
            // Arrange
            const int size = 1;

            float[] heights =
            {
        0f, 1f,
        0f, 1f
    };

            NavigationChunkData chunk = CreateChunk(size, heights);
            VoxelizationSettings settings = new(1f, 0.1f);

            Vector3 expectedNormal = Vector3.Normalize(
                new Vector3(-1f, 1f, 0f));

            // Act
            using Heightfield result =
                HeightfieldRasterizer.Rasterize(chunk, settings);

            // Assert
            Assert.Equal(1, result.SpanCount);

            HeightfieldSpan span = result.Spans[0];

            AssertNormal(expectedNormal, span.SurfaceNormal);
        }

        [Fact]
        public void Rasterize_TrianglesWithDifferentNormals_MergesWeightedNormals()
        {
            // Arrange
            const int size = 1;

            float[] heights =
            {
        0f, 1f,
        0f, 2f
    };

            NavigationChunkData chunk = CreateChunk(size, heights);
            VoxelizationSettings settings = new(1f, 0.1f);

            Vector3 normalA = Vector3.Normalize(
                new Vector3(-1f, 1f, 0f));

            Vector3 normalB = Vector3.Normalize(
                new Vector3(-2f, 1f, -1f));

            Vector3 expectedNormal = Vector3.Normalize(
                normalA + normalB);

            // Act
            using Heightfield result =
                HeightfieldRasterizer.Rasterize(chunk, settings);

            // Assert
            Assert.Equal(1, result.SpanCount);

            HeightfieldSpan span = result.Spans[0];

            AssertNormal(expectedNormal, span.SurfaceNormal);
        }


        private static void AssertNormal(
    Vector3 expected,
    Vector3 actual,
    float tolerance = 0.0001f)
        {
            Assert.InRange(
                Vector3.Distance(expected, actual),
                0f,
                tolerance);

            Assert.InRange(
                actual.Length(),
                1f - tolerance,
                1f + tolerance);
        }

        private static NavigationChunkData CreateChunk(
            int size,
            float[] heights,
            NavigationObstacleData[]? obstacles = null)
        {
            return new NavigationChunkData(
                chunkX: 0,
                chunkZ: 0,
                size: size,
                pivot: Vector2.Zero,
                heightMap: heights,
                areaMap: Array.Empty<byte>(),
                obstacles: obstacles ?? Array.Empty<NavigationObstacleData>());
        }

        private static NavigationObstacleData CreateCapsuleObstacle(
            Vector3 position,
            float radius,
            float height)
        {
            HitBoxData hitBox = new()
            {
                hitBoxType = HitBoxType.Capsule,
                CapsuleHitBox = new CapsuleHitBox
                {
                    Center = Vector3.Zero,
                    Rotation = Quaternion.Identity,
                    Radius = radius,
                    Height = height
                }
            };

            return new NavigationObstacleData(
                position,
                Quaternion.Identity,
                hitBox);
        }
    }
}
