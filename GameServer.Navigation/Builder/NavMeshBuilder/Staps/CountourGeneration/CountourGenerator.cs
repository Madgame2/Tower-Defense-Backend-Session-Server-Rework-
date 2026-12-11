using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Approximation;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Merge;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Raw;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Regions.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration
{
    internal static class CountourGenerator
    {
        public static ContoursMap Build(
            ConnectedHeightfield field,
            RegionSet regions)
        {
            // 1. Извлекаем необработанные границы.
            using var rawCountorursMap =
                RawMapBuilder.BuildRawCountur(
                    field,
                    regions);

            // 2. Объединяем и подготавливаем рёбра.
            using var mergedMap =
                ContourMerger.Build(
                    field,
                    regions,
                    rawCountorursMap);

            // 3. Строим последовательности вершин и рёбер.
            using var tracedMap =
                ContourTracer.Build(mergedMap);

            // 4. Разбиваем границы на сегменты,
            //    выполняем RDP и собираем контуры.
            using var boundaryMap =
                BoundaryExtractor.Build(
                    field,
                    regions,
                    tracedMap);

            // 5. Передаём владение итоговыми массивами
            //    в выходную сущность.
            return ContoursMap.TakeOwnership(boundaryMap);
        }
    }
}
