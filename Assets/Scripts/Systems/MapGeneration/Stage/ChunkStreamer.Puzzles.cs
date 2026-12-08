using System;
using System.Collections.Generic;
using UnityEngine;

namespace IBlameYou.Systems
{
    // ChunkStreamer 나눈 파일: 퍼즐 방 불러오기 (등불 순서·거울 룬). 바람 상자는 Load의 기능 switch에서 만든다.
    public partial class ChunkStreamer
    {
        // 퍼즐 방 "등불 순서"·"거울 룬" (Docs/PuzzleRoomDesign.md): 등불 셋 + 벽화(또는 거울). 셋을 순서대로 켜면 상자 자리에 유물 상자가 떨어진다.
        // 푼 방은 다시 와도 등불이 켜진 채이고, 유물을 안 골랐으면 상자가 남는다 (SpawnRelicChest가 takenRelics를 본다).
        private void LoadLanternPuzzle(int index, Transform root, ChunkData chunk, float ox, float oy)
        {
            List<IBlameYou.Puzzles.LanternPuzzle.LanternSpec> specs = null;
            int lowest = int.MaxValue;
            Vector2 mural = Vector2.zero;
            bool mirror = false;
            Vector2? chest = null;
            foreach (var f in chunk.Features)
            {
                if (f.Kind == FeatureKind.Lantern) lowest = Mathf.Min(lowest, f.Y);
                else if (f.Kind == FeatureKind.LanternMural) mural = new Vector2(ox + f.X + 0.5f, oy + f.Y);
                else if (f.Kind == FeatureKind.MirrorMural) { mural = new Vector2(ox + f.X + 0.5f, oy + f.Y); mirror = true; } // 거울 룬
                else if (f.Kind == FeatureKind.PuzzleChest) chest = new Vector2(ox + f.X + 0.5f, oy + f.Y);
            }
            if (lowest == int.MaxValue) return;

            foreach (var f in chunk.Features)
            {
                if (f.Kind != FeatureKind.Lantern) continue;
                (specs ?? (specs = new List<IBlameYou.Puzzles.LanternPuzzle.LanternSpec>())).Add(new IBlameYou.Puzzles.LanternPuzzle.LanternSpec
                {
                    Bottom = new Vector2(ox + f.X + 0.5f, oy + f.Y),
                    Element = (Element)f.ElementIndex,
                    Order = f.Direction,
                    Rise = f.Y - lowest
                });
            }

            bool solved = solvedPuzzles.Contains(index);
            var chestAt = chest ?? mural;
            IBlameYou.Puzzles.LanternPuzzle.Create(root, specs, mural, solved, () =>
            {
                solvedPuzzles.Add(index);
                IBlameYou.Core.RunStats.AddHeartDust(HeartDustRule.Puzzle); // 퍼즐을 풀면 영혼석
                if (root != null) SpawnRelicChest(root, index, chestAt, true);
            }, mirror, LanternFadeRule.FadeSeconds(chunk.Stage), // 스테이지 3부터 꺼지는 등불 (가안)
                () => rooms == null || currentRoom == index); // 방 밖에선 꺼지는 시간이 멈춤
            if (solved) SpawnRelicChest(root, index, chestAt, false);
        }

        // 퍼즐 방 "떠도는 정령" (2026-12-07 가안): 정령 셋 + 길 모양 벽화. 셋 다 켜면 상자 자리에 유물 상자 (등불 퍼즐과 같은 기록).
        private void LoadWispPuzzle(int index, Transform root, ChunkData chunk, float ox, float oy)
        {
            List<IBlameYou.Puzzles.WispPuzzle.WispSpec> specs = null;
            Vector2 mural = Vector2.zero;
            Vector2? chest = null;
            foreach (var f in chunk.Features)
            {
                if (f.Kind == FeatureKind.Wisp)
                    (specs ?? (specs = new List<IBlameYou.Puzzles.WispPuzzle.WispSpec>())).Add(new IBlameYou.Puzzles.WispPuzzle.WispSpec
                    {
                        Center = new Vector2(ox + f.X + 0.5f, oy + f.Y + WispPuzzleRules.BaseHeight),
                        Element = (Element)f.ElementIndex,
                        Path = (WispPath)f.Direction
                    });
                else if (f.Kind == FeatureKind.WispMural) mural = new Vector2(ox + f.X + 0.5f, oy + f.Y);
                else if (f.Kind == FeatureKind.PuzzleChest) chest = new Vector2(ox + f.X + 0.5f, oy + f.Y);
            }
            if (specs == null) return;

            bool solved = solvedPuzzles.Contains(index);
            var chestAt = chest ?? mural;
            IBlameYou.Puzzles.WispPuzzle.Create(root, specs, mural, solved, () =>
            {
                solvedPuzzles.Add(index);
                IBlameYou.Core.RunStats.AddHeartDust(HeartDustRule.Puzzle); // 퍼즐을 풀면 영혼석
                if (root != null) SpawnRelicChest(root, index, chestAt, true);
            }, WispPuzzleRules.PeriodFor(chunk.Stage));
            if (solved) SpawnRelicChest(root, index, chestAt, false);
        }

        // 퍼즐 방 "상성 금고" (2026-12-06): 금고 봉인문 + 상성 고리 벽화. 문을 다 열면 금고 안 상자 자리에 유물 상자.
        // 맞힌 단계는 두 속성 봉인문과 같은 기록(gateSteps, 방 번호)을 쓰고, 푼 방은 solvedPuzzles에 둔다 (등불 퍼즐과 같음).
        private void LoadCounterPuzzle(int index, Transform root, ChunkData chunk, float ox, float oy)
        {
            ChunkFeature? gate = null;
            Vector2 mural = Vector2.zero;
            Vector2? chest = null;
            foreach (var f in chunk.Features)
            {
                if (f.Kind == FeatureKind.CounterGate) gate = f;
                else if (f.Kind == FeatureKind.CounterMural) mural = new Vector2(ox + f.X + 0.5f, oy + f.Y);
                else if (f.Kind == FeatureKind.PuzzleChest) chest = new Vector2(ox + f.X + 0.5f, oy + f.Y);
            }
            if (gate == null) return;

            var g = gate.Value;
            var shown = g.HasSecondElement
                ? new[] { (Element)g.ElementIndex, (Element)g.SecondElementIndex }
                : new[] { (Element)g.ElementIndex };
            var gateBottom = new Vector2(ox + g.X + 0.5f, oy + g.Y);
            var chestAt = chest ?? gateBottom;
            bool solved = solvedPuzzles.Contains(index);
            IBlameYou.Puzzles.CounterSeal.Create(root, mural, gateBottom, chunk.GateHeight(g.X, g.Y), shown, solved,
                gateSteps.TryGetValue(index, out int kept) ? kept : 0,
                s => gateSteps[index] = s,
                () =>
                {
                    gateSteps.Remove(index);
                    solvedPuzzles.Add(index);
                    IBlameYou.Core.RunStats.AddHeartDust(HeartDustRule.Puzzle); // 퍼즐을 풀면 영혼석
                    if (root != null) SpawnRelicChest(root, index, chestAt, true);
                }, CounterPuzzleRules.HintAfterWrongFor(chunk.Stage)); // 스테이지 3부터 힌트가 늦게 (가안)
            if (solved) SpawnRelicChest(root, index, chestAt, false);
        }
    }
}
