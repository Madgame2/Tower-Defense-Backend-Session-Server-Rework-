using GameServer.Navigation._TEMP;
using GameServer.Navigation.Builder.NavMeshBuilder;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CompactHeightfieldGeneration;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Regions;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Regions.Alghoritms.Base;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Treangulate;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization.Meta;
using GameServer.Navigation.Builder.Staps.Regions.Alghoritms;
using GameServer.Navigation.Core.Input;
using GameServer.Navigation.NavigationMesh.Data;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Tests
{
    public class NavMeshBuildPipelineTests
    {
        private const int ChunkSize = 8;

        private static VoxelizationSettings CreateVoxelizationSettings()
        {
            return new VoxelizationSettings(1f, 0.1f);
        }

        private static NavigationChunkData CreateFlatChunk()
        {
            int vertexCount = (ChunkSize + 1) * (ChunkSize + 1);
            int cellCount = ChunkSize * ChunkSize;

            float[] heightMap = new float[vertexCount];
            byte[] areaMap = new byte[cellCount];

            Array.Fill(heightMap, 0f);
            Array.Fill(areaMap, (byte)1);

            return new NavigationChunkData(
                chunkX: 0,
                chunkZ: 0,
                size: ChunkSize,
                pivot: Vector2.Zero,
                heightMap: heightMap,
                areaMap: areaMap,
                obstacles: Array.Empty<NavigationObstacleData>()
            );
        }

        private static ConnectedHeightfieldRegionBuilder CreateRegionBuilder()
        {
            IRegionPartitioner partitioner =
                new MonotoneRegionPartitioner();

            return new ConnectedHeightfieldRegionBuilder(partitioner);
        }

        private static NavMeshBuildPipeline CreatePipeline()
        {
            return new NavMeshBuildPipeline(
                CreateVoxelizationSettings(),
                CreateRegionBuilder()
            );
        }

        // -------------------------------------------------------
        // 1. RASTERIZATION
        // -------------------------------------------------------

        [Fact]
        public void Rasterize_FlatChunk_ProducesHeightfield()
        {
            // Arrange
            var chunkData = CreateFlatChunk();

            // Act
            using var heightfield =
                HeightfieldRasterizer.Rasterize(
                    chunkData,
                    CreateVoxelizationSettings()
                );

            // Assert
            Assert.NotNull(heightfield);
        }

        // -------------------------------------------------------
        // 2. COMPACT HEIGHTFIELD
        // -------------------------------------------------------

        [Fact]
        public void BuildCompactHeightfield_FlatChunk_ProducesValidData()
        {
            // Arrange
            var chunkData = CreateFlatChunk();

            using var heightfield =
                HeightfieldRasterizer.Rasterize(
                    chunkData,
                    CreateVoxelizationSettings()
                );

            // Act
            using var compactData =
                CompactHeightfieldBuilder.Build(heightfield);

            // Assert
            Assert.NotNull(compactData);
        }

        // -------------------------------------------------------
        // 3. CONNECTIVITY
        // -------------------------------------------------------

        [Fact]
        public void BuildConnectivity_FlatChunk_ProducesValidConnections()
        {
            var chunkData = CreateFlatChunk();

            using var heightfield =
                HeightfieldRasterizer.Rasterize(
                    chunkData,
                    CreateVoxelizationSettings()
                );

            using var compactData =
                CompactHeightfieldBuilder.Build(heightfield);

            using var connectedData =
                CompactHeightfieldConnectivityBuilder.Build(compactData);

            Assert.NotNull(connectedData);

            Assert.True(
                connectedData.Columns.Length >=
                connectedData.Width * connectedData.Depth
            );

            Assert.True(
                connectedData.Spans.Length >= connectedData.SpanCount
            );

            Assert.True(
                connectedData.ConnectionOffsets.Length >=
                connectedData.SpanCount + 1
            );

            Assert.True(
                connectedData.Connections.Length >=
                connectedData.ConnectionCount
            );

            // Проверяем CSR offsets.
            Assert.Equal(0, connectedData.ConnectionOffsets[0]);

            for (int x = 0; x < connectedData.Width; x++)
            {
                for (int z = 0; z < connectedData.Depth; z++)
                {
                    int columnIndex = x * connectedData.Depth + z;

                    var column = connectedData.Columns[columnIndex];

                    Assert.True(
                        column.FirstSpan >= 0,
                        $"Negative FirstSpan. Column: ({x}, {z})"
                    );

                    Assert.True(
                        column.SpanCount >= 0,
                        $"Negative SpanCount. Column: ({x}, {z})"
                    );

                    Assert.True(
                        column.FirstSpan <= connectedData.SpanCount - column.SpanCount,
                        $"Column references spans outside logical range. " +
                        $"Column: ({x}, {z}), " +
                        $"FirstSpan: {column.FirstSpan}, " +
                        $"SpanCount: {column.SpanCount}, " +
                        $"TotalSpanCount: {connectedData.SpanCount}"
                    );
                }
            }

            Assert.Equal(
                connectedData.ConnectionCount,
                connectedData.ConnectionOffsets[connectedData.SpanCount]
            );
        }

        // -------------------------------------------------------
        // 4. REGIONS
        // -------------------------------------------------------

        [Fact]
        public void BuildRegions_FlatChunk_ProducesValidRegions()
        {
            // Arrange
            var chunkData = CreateFlatChunk();

            using var heightfield =
                HeightfieldRasterizer.Rasterize(
                    chunkData,
                    CreateVoxelizationSettings()
                );

            using var compactData =
                CompactHeightfieldBuilder.Build(heightfield);

            using var connectedData =
                CompactHeightfieldConnectivityBuilder.Build(compactData);

            var regionBuilder = CreateRegionBuilder();

            // Act
            using var regionsData =
                regionBuilder.Build(connectedData);

            // Assert
            Assert.NotNull(regionsData);

            Assert.Equal(
                connectedData.SpanCount,
                regionsData.SpanCount
            );

            Assert.True(regionsData.RegionCount >= 0);

            Assert.True(
                regionsData.SpanRegionIds.Length >= regionsData.SpanCount
            );

            // Проверяем назначение RegionId каждому Span.
            for (int i = 0; i < connectedData.SpanCount; i++)
            {
                int regionId = regionsData.SpanRegionIds[i];

                ConnectedHeightfieldSpan span =
                    connectedData.Spans[i];

                // Непроходимый Span не должен принадлежать региону.
                if (span.AreaId == NavigationArea.Null)
                {
                    Assert.True(
                        regionId == 0,
                        $"Non-walkable Span {i} has RegionId {regionId}. Expected 0."
                    );
                }
                else
                {
                    // Реальные регионы нумеруются от 1 до RegionCount.
                    Assert.True(
                        regionId >= 1 && regionId <= regionsData.RegionCount,
                        $"Walkable Span {i} has invalid RegionId {regionId}. " +
                        $"Expected range: [1, {regionsData.RegionCount}]."
                    );
                }
            }
        }

        // -------------------------------------------------------
        // 5. CONTOURS
        // -------------------------------------------------------

        [Fact]
        public void BuildContours_FlatChunk_ProducesValidContours()
        {
            // Arrange
            var chunkData = CreateFlatChunk();

            using var heightfield =
                HeightfieldRasterizer.Rasterize(
                    chunkData,
                    CreateVoxelizationSettings()
                );

            using var compactData =
                CompactHeightfieldBuilder.Build(heightfield);

            using var connectedData =
                CompactHeightfieldConnectivityBuilder.Build(compactData);

            var regionBuilder = CreateRegionBuilder();

            using var regionsData =
                regionBuilder.Build(connectedData);

            // Act
            using var contoursData =
                CountourGenerator.Build(
                    connectedData,
                    regionsData
                );

            // Assert
            Assert.NotNull(contoursData);
        }

        // -------------------------------------------------------
        // 6. TRIANGULATION
        // -------------------------------------------------------

        [Fact]
        public void Triangulate_FlatChunk_ProducesValidNavMeshMap()
        {
            // Arrange
            var chunkData = CreateFlatChunk();

            using var heightfield =
                HeightfieldRasterizer.Rasterize(
                    chunkData,
                    CreateVoxelizationSettings()
                );

            using var compactData =
                CompactHeightfieldBuilder.Build(heightfield);

            using var connectedData =
                CompactHeightfieldConnectivityBuilder.Build(compactData);

            var regionBuilder = CreateRegionBuilder();

            using var regionsData =
                regionBuilder.Build(connectedData);

            using var contoursData =
                CountourGenerator.Build(
                    connectedData,
                    regionsData
                );

            // Act
            using var navMeshMap =
                NavMeshTriangulator.Build(contoursData);

            // Assert
            Assert.NotNull(navMeshMap);

            // Проверяем итоговые данные, отделяя их от NavMeshMap.
            using var navMeshData = navMeshMap.DetachData();

            AssertNavMeshData(navMeshData);
        }

        // -------------------------------------------------------
        // 7. FULL PIPELINE
        // -------------------------------------------------------

        [Fact]
        public void CreateNavMeshData_FlatChunk_GeneratesValidNavMesh()
        {
            // Arrange
            var pipeline = CreatePipeline();
            var chunkData = CreateFlatChunk();

            // Act
            using var navMeshData =
                pipeline.CreateNavMeshData(chunkData);

            // Assert
            AssertNavMeshData(navMeshData);
        }

        // -------------------------------------------------------
        // COMMON ASSERTIONS
        // -------------------------------------------------------

        private static void AssertNavMeshData(NavMeshData navMeshData)
        {
            Assert.NotNull(navMeshData);

            Assert.NotNull(navMeshData.Vertices);
            Assert.NotNull(navMeshData.Triangles);
            Assert.NotNull(navMeshData.Regions);
            Assert.NotNull(navMeshData.Connections);

            Assert.True(navMeshData.VertexCount > 0);
            Assert.True(navMeshData.TriangleCount > 0);
            Assert.True(navMeshData.RegionCount > 0);

            Assert.True(
                navMeshData.Vertices.Length >= navMeshData.VertexCount
            );

            Assert.True(
                navMeshData.Triangles.Length >= navMeshData.TriangleCount
            );

            Assert.True(
                navMeshData.Regions.Length >= navMeshData.RegionCount
            );

            Assert.True(
                navMeshData.Connections.Length >= navMeshData.ConnectionCount
            );
        }
    }
}
