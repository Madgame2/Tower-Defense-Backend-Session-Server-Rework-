using GameServer.Domain.Services.Navigation.Models;
using GameServer.Navigation.Core.Tiles.Builders.MetaDataBuilder;
using GameServer.Navigation.Core.Tiles.Builders.Models;
using GameServer.Navigation.Core.Tiles.Meta;
using GameServer.Navigation.Core.Tiles.Notification;
using GameServer.Navigation.Core.Tiles.Notification.Delegates;
using GameServer.Navigation.NavigationMesh;
using GameServer.Navigation.NavigationMesh.Query;
using GameServer.Navigation.NavigationMesh.Query.Exceptions;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;


namespace GameServer.Navigation.Core.Tiles
{
    public class NavigationTile: INavigatonTile, INavTileChangeable
    {
        private readonly INavTileMetadataBuilder _metadataBuilder;

        private int _sourceRevision;
        private int _builtSourceRevision = -1;
        private readonly object _sync = new();
        private bool _isGenerating;
        private TaskCompletionSource<bool>? _readyCompletion;

        public event NavTileUpdate OnNavTileUpdate;

        public NavTileCoordinates Coordinates { get; }

        public NavMesh NavMesh { get; private set; }
        public NavMeshQuery Query { get; private set; }
        public NavTileMetadata Metadata { get; private set; }
        public NavigationTileBounds TileBounds { get; private set; }

        public int Revision { get; private set; }

        public NavigationTileState TileState
        {
            get
            {
                if (NavMesh == null)
                {
                    return _isGenerating
                        ? NavigationTileState.Generating
                        : NavigationTileState.NotGenerated;
                }

                return _sourceRevision != _builtSourceRevision
                    ? NavigationTileState.Dirty
                    : NavigationTileState.Ready;
            }
        }

        public int SourceRevision => _sourceRevision;

        public NavigationTile(NavTileCoordinates coordinates, NavigationTileBounds tileBounds)
        {
            Coordinates = coordinates;
            TileBounds = tileBounds;
        }

        public void UpdateNavMesh(NavMesh navMesh)
        {
            lock (_sync)
            {
                NavMesh = navMesh;

                Revision++;
            }
        }


        public void GetPath(Vector3 from, Vector3 to, Span<Vector3> result, out int count)
        {
            if (!Query.TryGetPath(NavMesh,from, to, out var navMeshPath))
                throw new NoPathException();

            using (navMeshPath)
            {
                ReadOnlySpan<Vector3> corners = navMeshPath.Corners;

                if (result.Length < corners.Length)
                    throw new ArgumentException("Result buffer is too small.", nameof(result));

                corners.CopyTo(result);
                count = corners.Length;
            }

        }

        public bool TryApplyBuildResult(
            NavTileBuildResult result,
            int sourceRevision)
        {
            lock (_sync)
            {
                if (_sourceRevision != sourceRevision)
                    return false;

                NavMesh = result.navMesh;
                Metadata = result.metadata;
                TileBounds = result.tileBounds;
                Query = result.query;

                return true;
            }
        }

        public bool TryCompleteBuild(int sourceRevision)
        {
            TaskCompletionSource<bool>? completion;

            lock (_sync)
            {
                if (_sourceRevision != sourceRevision)
                    return false;

                _builtSourceRevision = sourceRevision;
                _isGenerating = false;

                completion = _readyCompletion;
                _readyCompletion = null;
            }

            completion?.TrySetResult(true);

            return true;
        }

        public void FailBuild(Exception exception)
        {
            TaskCompletionSource<bool>? completion;

            lock (_sync)
            {
                _isGenerating = false;

                completion = _readyCompletion;
                _readyCompletion = null;
            }

            completion?.TrySetException(exception);
        }

        public bool TryBeginBuild(out Task readyTask)
        {
            lock (_sync)
            {
                // Кто-то уже занимается генерацией или перестроением.
                if (_isGenerating)
                {
                    readyTask = _readyCompletion!.Task;
                    return false;
                }

                if (TileState == NavigationTileState.Ready)
                {
                    readyTask = Task.CompletedTask;
                    return false;
                }

                _isGenerating = true;

                _readyCompletion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

                readyTask = _readyCompletion.Task;

                return true;
            }
        }
    }
}
