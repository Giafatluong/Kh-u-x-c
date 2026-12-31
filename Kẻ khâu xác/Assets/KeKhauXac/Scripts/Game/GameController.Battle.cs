using System.Collections;
using System.Collections.Generic;
using System.Linq;
using KeKhauXac.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KeKhauXac.Game
{
    /// <summary>Phát lại trận đấu từ danh sách sự kiện, và bảng số liệu sau trận.</summary>
    public sealed partial class GameController
    {
        const int LogLines = 13;

        readonly BattleClock clock = new BattleClock();
        readonly Dictionary<Fighter, CardView> cards = new Dictionary<Fighter, CardView>();
        readonly Dictionary<AbilityDef, Image> abilityTiles = new Dictionary<AbilityDef, Image>();
        /// <summary>Ô đang vẽ của từng con. Fighter.Slot là ô lúc hết trận.</summary>
        readonly Dictionary<Fighter, int> shownSlots = new Dictionary<Fighter, int>();
        // Trận vừa đánh, giữ lại để xem lại sau khi run đã sang bước khác.
        BattleReport lastReport;
        Encounter lastEncounter;
        List<string> lastNews = new List<string>();
        /// <summary>Khoảng giữa màn hình: nhật ký lúc đánh, bảng số liệu lúc xong.</summary>
        RectTransform center;

        void StartBattle()
        {
            lastEncounter = run.Encounter;
            lastReport = run.Fight();
            lastNews = profile.Record(run, lastEncounter, lastReport);
            StoreRun();
            ProfileStore.Save(profile);
            PlayBattle();
        }

        void PlayBattle()
        {
            StopAllCoroutines();
            clock.Paused = false;

            Ui.Clear(root);
            SetBigSlots(lastEncounter.Slots);
            SetField(false);
            Ui.Label(root, "Trận đấu", 20, 2, 400, 44, 32, Ui.Light, TextAnchor.MiddleLeft, FontStyle.Bold);
            DrawCorner(176);
            DrawEncounterTitle(lastEncounter);
            DrawColumnTitles();

            cards.Clear();
            foreach (var fighter in lastReport.Fighters) shownSlots[fighter] = fighter.StartSlot;
            foreach (var fighter in lastReport.Fighters.Where(f => !f.Summoned)) cards[fighter] = CreateCard(fighter);
            center = Ui.Rect("Center", root, CenterX, FieldTop, CenterWidth, 900);
            StartCoroutine(Playback(lastReport));
        }

        /// <summary>Bỏ qua: dừng mọi chuyển động, xếp lại sân như lúc trận kết thúc rồi hiện bảng số liệu.</summary>
        void SkipBattle()
        {
            StopAllCoroutines();
            foreach (var card in cards.Values) Destroy(card.gameObject);
            cards.Clear();
            foreach (var fighter in lastReport.Fighters) shownSlots[fighter] = fighter.Slot;
            RefreshBigSlots(lastReport.Fighters.Where(f => f.Alive));
            foreach (var fighter in lastReport.Fighters.Where(f => f.Alive))
            {
                cards[fighter] = CreateCard(fighter, true);
                cards[fighter].SetHp(fighter.Hp, fighter.MaxHp);
            }
            ShowResult(lastReport);
        }

        CardView CreateCard(Fighter fighter, bool afterBattle = false) => fighter.Side == Side.Player
            ? CardView.Create(root, PlayerX(shownSlots[fighter]), PlayerY(shownSlots[fighter]), afterBattle ? fighter.WornBuild() : fighter.Build, run.Abilities, fighter.StartSlot)
            : CreateEnemyCard(fighter);

        CardView CreateEnemyCard(Fighter fighter)
        {
            // Địch được gọi thêm vào ô của con đã chết thì mang khuôn mặt khác con đó.
            int face = FaceOf(lastEncounter, fighter.StartSlot) + (fighter.Summoned ? 1 : 0);
            var card = CardView.Create(root, SlotCenter(true, shownSlots[fighter]), fighter.Enemy, face, fighter.MaxHp, lastEncounter.BonusDamage);
            card.gameObject.AddComponent<HoverTip>().Text = EnemyHint(fighter.Enemy, lastEncounter);
            Feel.Card(card);
            return card;
        }

        /// <summary>Trùm bị kéo sang ô khác thì ô rộng cũng dời theo.</summary>
        void RefreshBigSlots(IEnumerable<Fighter> standing)
        {
            System.Array.Clear(bigSlots, 0, bigSlots.Length);
            foreach (var fighter in standing)
                if (fighter.Side == Side.Enemy && CardView.IsBig(fighter.Enemy)) bigSlots[shownSlots[fighter]] = true;
        }

        IEnumerator Playback(BattleReport report)
        {
            var roundLabel = Ui.Label(center, "Vào trận", 0, 0, CenterWidth, 44, 30, Ui.Light, style: FontStyle.Bold);
            var log = Ui.Label(center, "", 40, 60, CenterWidth - 80, 440, 20, Ui.Light, TextAnchor.LowerCenter);
            DrawSpeedButtons();
            // Lá bài trùm rộng hơn nên đẩy hàng khả năng sang trái cho khỏi chạm.
            float extra = ColumnWidthOf(true, 0) + ColumnWidthOf(true, Battle.RowSize) - CardView.Width * 2;
            DrawAbilities(center, (CenterWidth - run.Abilities.Owned.Count * AbilityStep - extra) / 2, 640, true);

            var lines = new Queue<string>();
            void Log(string line)
            {
                lines.Enqueue(line);
                if (lines.Count > LogLines) lines.Dequeue();
                log.text = string.Join("\n", lines);
            }

            yield return clock.Wait(0.5f);
            foreach (var ability in run.JustEvolved)
            {
                Log($"{ability.Name} tiến hóa thành {ability.EvolvedName}");
                Sounds.Play(Sound.Evolve);
                yield return FlashAbility(ability);
                yield return clock.Wait(0.6f);
            }

            // Mỗi kích hoạt nối tiếp trong một chuỗi thì cao giọng hơn một chút, để nghe ra combo.
            int chain = 0;
            // Con ra đòn sau khi chết hiện lại chốc lát rồi mới rã.
            CardView ghost = null;
            var events = report.Events;
            for (int i = 0; i < events.Count;)
            {
                var first = events[i];
                if (ghost != null && !IsImpact(first.Type) && !IsPartEvent(first.Type) && first.Type != BattleEventType.Move)
                {
                    StartCoroutine(ghost.Tear(clock));
                    ghost = null;
                }
                switch (first.Type)
                {
                    case BattleEventType.RoundStart:
                        roundLabel.text = $"Vòng {first.Round}";
                        chain = 0;
                        yield return clock.Wait(0.35f);
                        i++;
                        break;

                    case BattleEventType.Activate:
                        Log($"{TextUtil.Capitalize(ZombieBuild.TriggerText(first.Trigger))}: {NameOf(first.Actor)} ra đòn");
                        chain = first.Trigger == Trigger.OnTurn ? 0 : chain + 1;
                        Sounds.Play(Sounds.Of(first.Trigger), 1 + 0.08f * Mathf.Clamp(chain - 1, 0, 8));
                        if (cards[first.Actor].IsTorn)
                        {
                            ghost = CreateCard(first.Actor);
                            ghost.CopyBrokenFrom(cards[first.Actor]);
                            ghost.SetHp(0);
                            Destroy(cards[first.Actor].gameObject);
                            cards[first.Actor] = ghost;
                        }
                        yield return cards[first.Actor].FlashHead(clock);
                        i++;
                        break;

                    case BattleEventType.Ability:
                        Log($"{run.Abilities.NameOf(first.Ability)}: {NameOf(first.Target)} {(first.Ability == AbilityCatalog.NerveLink ? "ra đòn theo" : "vừa chết")}");
                        Sounds.Play(Sound.Ability);
                        yield return FlashAbility(first.Ability);
                        i++;
                        break;

                    case BattleEventType.Revive:
                        Log(first.Actor == null
                            ? $"{NameOf(first.Target)} sống lại với {first.HpAfter} máu"
                            : $"{NameOf(first.Actor)} khâu lại {NameOf(first.Target)}, còn {first.HpAfter} máu");
                        Sounds.Play(Sound.Revive);
                        var old = cards[first.Target];
                        cards[first.Target] = CreateCard(first.Target);
                        cards[first.Target].CopyBrokenFrom(old);
                        cards[first.Target].SetHp(first.HpAfter, first.MaxHpAfter);
                        Destroy(old.gameObject);
                        yield return clock.Wait(0.5f);
                        i++;
                        break;

                    case BattleEventType.PartWorn:
                    case BattleEventType.PartBroken:
                        // Dao mổ làm mòn nhiều phần của một con cùng lúc thì gộp lại.
                        var hurt = cards[first.Target];
                        var brokenKinds = new List<string>();
                        for (; i < events.Count && IsPartEvent(events[i].Type) && events[i].Target == first.Target; i++)
                        {
                            var part = TextUtil.NameOf(events[i].Part);
                            if (events[i].Type == BattleEventType.PartWorn)
                            {
                                Log($"{NameOf(first.Target)}: {part} còn {events[i].Amount} độ bền");
                                continue;
                            }
                            Log($"{NameOf(first.Target)} mất {part} tới hết trận");
                            hurt.MarkBroken(events[i].Slot);
                            brokenKinds.Add(part);
                        }
                        hurt.SetHp(first.HpAfter, first.MaxHpAfter);
                        StartCoroutine(hurt.FloatText(clock, brokenKinds.Count > 0 ? "Mất " + string.Join(", ", brokenKinds) : "Mòn", Ui.Warning));
                        Sounds.Play(Sound.Break);
                        yield return hurt.Shake(clock);
                        yield return clock.Wait(0.35f);
                        break;

                    case BattleEventType.Combo:
                        Log($"{NameOf(first.Target)} có combo {first.Combo.Name}: {TextUtil.Uncapitalize(first.Combo.Description)}");
                        StartCoroutine(cards[first.Target].FloatText(clock, first.Combo.Name, Ui.Warning));
                        Sounds.Play(Sound.Combo);
                        yield return clock.Wait(0.4f);
                        i++;
                        break;

                    case BattleEventType.Tool:
                        Log($"{NameOf(first.Actor)} {ToolText(first.Actor.Enemy.Tool)}");
                        Sounds.Play(Sound.Block);
                        yield return cards[first.Actor].FlashHead(clock);
                        i++;
                        break;

                    case BattleEventType.BloodDraw:
                        Log($"{NameOf(first.Target)} rút máu {NameOf(first.Actor)}, đứng lại với {first.HpAfter} máu");
                        cards[first.Target].SetHp(first.HpAfter);
                        cards[first.Actor].SetHp(0);
                        yield return cards[first.Target].FlashHead(clock);
                        i++;
                        break;

                    case BattleEventType.Summon:
                        // Zombie đứng dậy từ xác địch là nhờ khả năng Bầy đói đã tiến hóa.
                        Log(first.Actor.Side == first.Target.Side
                            ? $"{NameOf(first.Actor)} gọi thêm {first.Target.Name}"
                            : $"{run.Abilities.NameOf(AbilityCatalog.Hunger)}: {first.Target.Name} đứng dậy từ xác {NameOf(first.Actor)}");
                        Sounds.Play(Sound.Summon);
                        cards[first.Target] = CreateCard(first.Target);
                        yield return clock.Wait(0.5f);
                        i++;
                        break;

                    case BattleEventType.Move:
                        // Hai con đổi chỗ thì trượt cùng lúc. Ô của trùm rộng hơn, nên các con cùng cột cũng phải nhích theo.
                        for (; i < events.Count && events[i].Type == BattleEventType.Move && events[i].Group == first.Group; i++)
                        {
                            var moved = events[i].Target;
                            int slot = events[i].Amount;
                            Log($"{NameOf(moved)} chuyển sang {(slot < Battle.RowSize ? "hàng trước" : "hàng sau")}");
                            shownSlots[moved] = slot;
                        }
                        RefreshBigSlots(cards.Where(c => !c.Value.IsTorn).Select(c => c.Key));
                        foreach (var card in cards)
                            if (!card.Value.IsTorn) StartCoroutine(card.Value.MoveTo(clock, SlotCenter(card.Key.Side == Side.Enemy, shownSlots[card.Key])));
                        Sounds.Play(Sound.Move);
                        yield return clock.Wait(0.35f);
                        break;

                    case BattleEventType.Burst:
                        Log($"{NameOf(first.Actor)} nổ tung");
                        Sounds.Play(Sound.Break);
                        yield return clock.Wait(0.2f);
                        i++;
                        break;

                    case BattleEventType.HeadChange:
                        Log($"Gen Bất ổn: {NameOf(first.Target)} đổi sang {first.Target.Build[SewSlot.Head].Name}");
                        yield return cards[first.Target].FlashHead(clock);
                        i++;
                        break;

                    case BattleEventType.Death:
                        Sounds.Play(Sound.Death);
                        // Gộp các con chết cùng lúc.
                        for (; i < events.Count && events[i].Type == BattleEventType.Death; i++)
                        {
                            Log($"{NameOf(events[i].Target)} gục");
                            StartCoroutine(cards[events[i].Target].Tear(clock));
                        }
                        yield return clock.Wait(0.5f);
                        break;

                    default:
                        int group = first.Group;
                        if (first.Actor != null && first.Actor != first.Target && !IsFromAbility(events, i))
                            StartCoroutine(cards[first.Actor].Lunge(clock, first.Actor.Side == Side.Player ? Vector2.right : Vector2.left));
                        yield return clock.Wait(0.12f);
                        Sounds.Play(SoundOf(first));
                        for (; i < events.Count && events[i].Group == group && IsImpact(events[i].Type); i++)
                            ShowImpact(events[i], cards[events[i].Target], Log);
                        yield return clock.Wait(0.45f);
                        break;
                }
            }

            yield return clock.Wait(0.4f);
            if (ghost != null) yield return ghost.Tear(clock);
            ShowResult(report);
        }

        static Sound SoundOf(BattleEvent e)
        {
            switch (e.Type)
            {
                case BattleEventType.Dodge: return Sound.Dodge;
                case BattleEventType.Block: return Sound.Block;
                case BattleEventType.Heal: return Sound.Heal;
                case BattleEventType.Fatigue: return Sound.Drain;
                default: return e.Amount == 0 ? Sound.Block : Sound.Hit;
            }
        }

        /// <summary>Đòn do khả năng hay do xác nổ gây ra thì lá bài đã chết không lao tới.</summary>
        static bool IsFromAbility(List<BattleEvent> events, int index) =>
            index > 0 && (events[index - 1].Type == BattleEventType.Ability || events[index - 1].Type == BattleEventType.Burst);

        IEnumerator FlashAbility(AbilityDef ability)
        {
            if (!abilityTiles.TryGetValue(ability, out var tile) || tile == null) yield break;
            tile.color = Color.white;
            yield return clock.Wait(0.35f);
            tile.Paint(Ui.ColorOf(ability.Tier));
        }

        static bool IsPartEvent(BattleEventType type) => type == BattleEventType.PartBroken || type == BattleEventType.PartWorn;

        static string ToolText(ScientistTool tool) =>
            tool == ScientistTool.Gas ? "xả Bình khí" : tool == ScientistTool.Scalpel ? "rút Dao mổ" : "tiêm Vaccine";

        static bool IsImpact(BattleEventType type) =>
            type == BattleEventType.Hit || type == BattleEventType.Dodge || type == BattleEventType.Block ||
            type == BattleEventType.Heal || type == BattleEventType.Fatigue;

        void ShowImpact(BattleEvent e, CardView card, System.Action<string> log)
        {
            card.SetHp(e.HpAfter);
            switch (e.Type)
            {
                case BattleEventType.Dodge:
                    log($"{NameOf(e.Target)} né được");
                    StartCoroutine(card.FloatText(clock, "Né", Ui.Light));
                    break;
                case BattleEventType.Block:
                    log($"{NameOf(e.Target)} chặn được đòn (combo {ComboCatalog.Breachers.Name})");
                    StartCoroutine(card.FloatText(clock, "Chặn", Ui.Light));
                    break;
                case BattleEventType.Heal:
                    log($"{NameOf(e.Target)} hồi {e.Amount} máu");
                    StartCoroutine(card.FloatText(clock, $"+{e.Amount}", Ui.Good));
                    break;
                default:
                    if (e.Amount == 0)
                    {
                        log($"{NameOf(e.Target)} chặn hết sát thương");
                        StartCoroutine(card.FloatText(clock, "Chặn", Ui.Light));
                        break;
                    }
                    log(e.Type == BattleEventType.Fatigue
                        ? $"{NameOf(e.Target)} cạn dần, mất {e.Amount} máu"
                        : $"{NameOf(e.Target)} mất {e.Amount} máu");
                    StartCoroutine(card.FloatText(clock, $"-{e.Amount}", Ui.Thread));
                    StartCoroutine(card.Shake(clock));
                    break;
            }
        }

        string NameOf(Fighter fighter)
        {
            int slot = shownSlots[fighter];
            return $"{fighter.Name} ({(fighter.Side == Side.Player ? "bạn" : "địch")} {(slot < Battle.RowSize ? "trước" : "sau")} {slot % Battle.RowSize + 1})";
        }

        void DrawSpeedButtons()
        {
            const float y = 540;
            Text pauseText = null, speedText = null;
            var pause = Ui.Button(center, "", 170, y, 200, 56, () =>
            {
                clock.Paused = !clock.Paused;
                pauseText.text = clock.Paused ? "Chạy tiếp" : "Tạm dừng";
            }, Ui.EmptySlot);
            pauseText = pause.GetComponentInChildren<Text>();
            pauseText.text = "Tạm dừng";

            var speed = Ui.Button(center, "", 400, y, 200, 56, () =>
            {
                clock.Speed = clock.Speed > 1 ? 1 : 2;
                speedText.text = $"Tốc độ {clock.Speed}x";
            }, Ui.EmptySlot);
            speedText = speed.GetComponentInChildren<Text>();
            speedText.text = $"Tốc độ {clock.Speed}x";

            Ui.Button(center, "Bỏ qua", 630, y, 200, 56, SkipBattle, Ui.EmptySlot);
        }

        void ShowResult(BattleReport report)
        {
            Ui.Clear(center);
            Sounds.Play(report.Won ? Sound.Win : Sound.Lose);
            Ui.Label(center, report.Won ? "THẮNG" : "THUA", 0, 0, CenterWidth, 70, 54, report.Won ? Ui.Good : Ui.Thread, style: FontStyle.Bold);
            Ui.Label(center, $"Sau {report.Rounds} vòng", 0, 70, CenterWidth, 30, 20, Ui.Muted);

            float[] columns = { 60, 480, 640, 800 };
            string[] titles = { "Tên", "Kích hoạt", "Sát thương", "Hồi máu" };
            for (int c = 0; c < titles.Length; c++)
                Ui.Label(center, titles[c], columns[c], 112, c == 0 ? 400 : 150, 30, 18, Ui.Muted, c == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);

            // Trùm gọi thêm nhiều địch thì thu hàng lại cho vừa bảng.
            float rowHeight = Mathf.Min(32, 390f / report.Fighters.Count);
            float y = 146;
            foreach (var fighter in report.Fighters)
            {
                var color = !fighter.Alive ? Ui.Muted : fighter.Side == Side.Player ? Ui.Paper : Ui.EnemyPaper;
                Ui.Label(center, NameOf(fighter) + (fighter.Alive ? "" : ", đã gục"), columns[0], y, 420, 30, 19, color, TextAnchor.MiddleLeft);
                int[] values = { fighter.Activations, fighter.DamageDealt, fighter.HealingDone };
                for (int c = 0; c < values.Length; c++)
                    Ui.Label(center, values[c].ToString(), columns[c + 1], y, 150, 30, 19, color);
                y += rowHeight;
            }

            Ui.Button(center, "Xem lại", 220, 550, 260, 64, PlayBattle, Ui.EmptySlot, 26);
            Ui.Button(center, NextLabel(), 520, 550, 260, 64, ShowNext, size: 26);
            Ui.Label(center, NextHint(report), 0, 626, CenterWidth, 150, 20, Ui.Paper, TextAnchor.UpperCenter);
        }

        string NextLabel()
        {
            switch (run.Phase)
            {
                case RunPhase.Loot: return "Nhặt bộ phận";
                case RunPhase.Ability: return "Chọn khả năng";
                case RunPhase.Path: return "Đi tiếp";
                case RunPhase.Sewing: return "Về bàn khâu";
                case RunPhase.Ending: return "Khép lại câu chuyện";
                default: return "Kết thúc run";
            }
        }

        string NextHint(BattleReport report)
        {
            var lines = new List<string>();
            if (run.WearNotes.Count > 0) lines.Add("Mòn vì đã chết: " + string.Join(", ", run.WearNotes) + ".");
            if (report.Won)
            {
                lines.InsertRange(0, lastNews);
                if (HiddenParts.HiddenIn(lastEncounter) is HiddenPart part && !profile.Has(part)) lines.Add(HiddenParts.HintOf(part));
                if (run.Phase == RunPhase.Sewing) lines.Add("Ông ta đã khâu xác hai trùm bạn vừa hạ. Chuẩn bị cho trận cuối.");
                return string.Join("\n", lines);
            }
            if (run.Phase == RunPhase.Lost || run.LostFinal) return "";
            lines.Insert(0, $"Đã thua {run.Losses}/{run.MaxLosses} trận. " + (lastEncounter.IsBoss ? "Bạn phải đánh lại trùm này." : "Bạn đi tiếp nhưng không nhặt được gì."));
            return string.Join("\n", lines);
        }

        void ShowNext()
        {
            SaveRun();
            if (run.Phase == RunPhase.Loot) ShowLoot();
            else if (run.Phase == RunPhase.Ability) ShowAbilityChoice();
            else if (run.Phase == RunPhase.Path) ShowPath();
            else if (run.Phase == RunPhase.Event) ShowEvent();
            else if (run.Phase == RunPhase.Sewing) ShowSewing();
            else if (run.Phase == RunPhase.Ending) ShowEndingChoice();
            else ShowRunEnd();
        }
    }
}
