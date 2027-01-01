using System;
using System.Collections.Generic;
using ARCombatArena.AR;
using ARCombatArena.Combat;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ARCombatArena.Tests
{
    /// <summary>
    /// The feet of the test player. It walks at the player's speed, around pillars and crates, and every step obeys the
    /// same rule as the real controls (<see cref="SimulatedRoom.IsClear"/>). It never jumps to a place it cannot reach.
    /// </summary>
    internal sealed class Walker
    {
        private const float CellSize = 0.18f;

        private static readonly Vector2Int[] Ways = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        private readonly SimulatedRoom room;
        private readonly Transform eye;
        private readonly float step;
        private readonly int stepsPerCell;
        private readonly Queue<Vector3> path = new Queue<Vector3>();

        public Walker(CombatDirector director, float tick)
        {
            room = Object.FindFirstObjectByType<SimulatedRoom>();
            eye = director.Space.Viewer.transform;
            step = room.WalkSpeed * tick;
            stepsPerCell = Mathf.Max(1, Mathf.RoundToInt(CellSize / step));
        }

        public bool Walking => path.Count > 0;
        /// <summary>Metres walked so far.</summary>
        public float Walked { get; private set; }

        public Vector3 Floor => OnFloor(eye.position);

        /// <summary>Plans the shortest way to a place that will do.</summary>
        /// <returns>False when no such place can be reached on foot.</returns>
        public bool Plan(Func<Vector3, bool> willDo)
        {
            path.Clear();
            var found = Explore(willDo, out var from, out var start);
            if (found == null) return false;
            var cells = new List<Vector2Int>();
            for (var cell = found.Value; cell != Vector2Int.zero; cell = from[cell]) cells.Add(cell);
            cells.Reverse();
            var last = Vector2Int.zero;
            foreach (var cell in cells)
            {
                for (int i = 1; i <= stepsPerCell; i++) path.Enqueue(Between(start, last, cell, i));
                last = cell;
            }
            return true;
        }

        /// <summary>Every place that can be reached on foot, a few centimetres apart.</summary>
        public List<Vector3> Reachable()
        {
            Explore(_ => false, out var from, out var start);
            var places = new List<Vector3> { start };
            foreach (var cell in from.Keys) places.Add(At(start, cell));
            return places;
        }

        public void Stop() => path.Clear();

        /// <summary>One tick of walking along the planned way.</summary>
        public void Step()
        {
            if (path.Count == 0) return;
            Vector3 next = path.Dequeue();
            Physics.SyncTransforms();
            if (!room.IsClear(next, SimulatedRoom.BodyRadius)) throw new InvalidOperationException("The test player would walk through an obstacle at " + next);
            Walked += SafeSpawn.FlatDistance(next, eye.position);
            eye.position = new Vector3(next.x, eye.position.y, next.z);
        }

        /// <summary>Whether nothing but robots, which move, stands between a place and an objective.</summary>
        public bool Sees(Vector3 floor, Objective goal)
        {
            Vector3 from = new Vector3(floor.x, eye.position.y, floor.z), way = goal.Centre - from;
            foreach (var hit in Physics.RaycastAll(from, way.normalized, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<Enemy>() == null && hit.collider.GetComponentInParent<Objective>() != goal) return false;
            return true;
        }

        private Vector2Int? Explore(Func<Vector3, bool> willDo, out Dictionary<Vector2Int, Vector2Int> from, out Vector3 start)
        {
            Physics.SyncTransforms();
            start = Floor;
            from = new Dictionary<Vector2Int, Vector2Int>();
            if (willDo(start)) return Vector2Int.zero;
            var open = new Queue<Vector2Int>();
            open.Enqueue(Vector2Int.zero);
            while (open.Count > 0)
            {
                var cell = open.Dequeue();
                foreach (var way in Ways)
                {
                    var next = cell + way;
                    if (next == Vector2Int.zero || from.ContainsKey(next)) continue;
                    bool clear = true;
                    for (int i = 1; i <= stepsPerCell && clear; i++) clear = room.IsClear(Between(start, cell, next, i), SimulatedRoom.BodyRadius);
                    if (!clear) continue;
                    from[next] = cell;
                    if (willDo(At(start, next))) return next;
                    open.Enqueue(next);
                }
            }
            return null;
        }

        private Vector3 At(Vector3 start, Vector2Int cell) => start + new Vector3(cell.x, 0, cell.y) * (step * stepsPerCell);
        private Vector3 Between(Vector3 start, Vector2Int a, Vector2Int b, int i) => Vector3.Lerp(At(start, a), At(start, b), i / (float)stepsPerCell);
        private Vector3 OnFloor(Vector3 place) => new Vector3(place.x, room.transform.position.y, place.z);
    }
}
