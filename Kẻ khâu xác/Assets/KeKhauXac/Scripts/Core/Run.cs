using System;
using System.Collections.Generic;
using System.Linq;

namespace KeKhauXac.Core
{
    public enum RunPhase { Path, Sewing, Loot, Ability, Ending, Won, Lost, Event }

    /// <summary>Hai kết thúc của game: Bá chủ và Hi sinh.</summary>
    public enum Ending { Overlord, Sacrifice }

    /// <summary>Các con số của một run. Muốn cân bằng lại thì sửa ở đây.</summary>
    public static class RunRules
    {
        public const int StageCount = 3;
        public const int FightsPerStage = 4;
        public const int FightCount = StageCount * FightsPerStage;
        public const int MaxLosses = 3;
        /// <summary>Trận đầu tiên có thể có sự kiện, và phần trăm cơ hội mỗi lần chọn đường.</summary>
        public const int EventsFromFight = 2;
        public const int EventChance = 40;
        /// <summary>Số trận thua tối đa khi có Khế ước máu.</summary>
        public const int PactMaxLosses = 2;
        public const int RerollPrice = 1;
        public const int SellPrice = 1;
        public const int BasicZombiePrice = 4;
        /// <summary>Cửa hàng bán Chân từ trận này (tính từ 1).</summary>
        public const int LegsFromFight = 3;
        /// <summary>Não bán từ sau trùm đầu tiên.</summary>
        public const int BrainsFromFight = FightsPerStage + 1;
        public const int RepairPrice = 1;
        /// <summary>Số bản giống nhau trong kho để ghép thành cấp 2.</summary>
        public const int MergeCount = 3;

        public const int AbilityOptions = 3;
        public const int AbilityRerolls = 2;
        /// <summary>Thịt cộng thêm cho trận sau khi bỏ qua thẻ khả năng.</summary>
        public const int SkipAbilityMeat = 3;

        /// <summary>Máu cộng thêm cho Nhà khoa học, hai đệ và địch được gọi thêm ở trận cuối.</summary>
        public const int FinalBonusHp = 30;
        /// <summary>Máu cộng thêm cho địch thường ở chặng 1, 2, 3. GDD không có, thêm vì địch cuối run quá yếu.</summary>
        public const int FinalBonusDamage = 2;
        static readonly int[] BonusDamage = { 0, 0, 1 };
        static readonly int[] BonusHp = { 0, 5, 14 };

        /// <summary>Trận 13 vẫn tính là chặng 3.</summary>
        public static int StageOf(int fightNumber) => Math.Min(StageCount, (fightNumber - 1) / FightsPerStage + 1);

        public static int BonusDamageAt(int fightNumber) => BonusDamage[StageOf(fightNumber) - 1];
        public static int BonusHpAt(int fightNumber) => BonusHp[StageOf(fightNumber) - 1];

        public static bool IsBossFight(int fightNumber) => fightNumber % FightsPerStage == 0;

        /// <summary>Chọn khả năng sau trận 2, 4, 6, 8 và 10.</summary>
        public static bool GivesAbility(int fightNumber) => fightNumber % 2 == 0 && fightNumber < FightCount;

        static readonly int[] TierWeights = { 70, 25, 5 };
        static readonly int[] BossTierWeights = { 0, 70, 30 };

        public static int WeightOf(AbilityTier tier, bool afterBoss) => (afterBoss ? BossTierWeights : TierWeights)[(int)tier];

        public static int PriceOf(PartDef part) => part == PartCatalog.TorsoThin ? 1 : part.Kind == PartKind.Brain ? 4 : 3;
    }

    /// <summary>Những gì được quyết định trước khi run bắt đầu.</summary>
    public sealed class RunSetup
    {
        public BodyDef Body = BodyCatalog.GraveDigger;
        public List<HiddenPart> Powers = new List<HiddenPart>();
        /// <summary>Run đầu tiên: Cảnh sát trưởng, Xe bọc thép, Nhà khoa học với Vaccine.</summary>
        public bool FixedBosses;
        /// <summary>Tên các trùm vừa gặp ở run trước.</summary>
        public List<string> AvoidBosses = new List<string>();
        public bool FinalUnlocked;
        /// <summary>Mã các bộ phận chưa mở khóa. Để trống thì run có đủ mọi bộ phận.</summary>
        public List<string> Locked = new List<string>();
    }

    /// <summary>
    /// Một run: 12 trận, trùm ở trận 4, 8 và 12, có thể thêm trận cuối. Giữ bầy, kho, Thịt, cửa hàng
    /// và phần thưởng, không phụ thuộc Unity nên kiểm tra và mô phỏng được bằng code.
    /// </summary>
    public sealed partial class Run
    {
        readonly SavedRandom random;
        readonly RunSetup setup;
        readonly EnemyDef[] bosses;
        readonly Dictionary<Piece, int> stash = new Dictionary<Piece, int>();
        readonly List<string> wearNotes = new List<string>();
        readonly PartDef[] shop;
        readonly List<Encounter> paths = new List<Encounter>();
        readonly HashSet<string> seenEncounters = new HashSet<string>();
        readonly List<PartDef> lootParts = new List<PartDef>();
        readonly List<PartDef> lootGenes = new List<PartDef>();
        readonly List<AbilityDef> abilityOptions = new List<AbilityDef>();
        bool lostLastFight;
        bool evaded;
        int bonusMeat;
        ZombieBuild heartZombie;

        public readonly ZombieBuild[] Squad = new ZombieBuild[Battle.SlotCount];

        public RunPhase Phase { get; private set; }
        public BodyDef Body => setup.Body;
        /// <summary>Trùm của chặng 1, 2 và 3, biết trước từ đầu run.</summary>
        public IReadOnlyList<EnemyDef> Bosses => bosses;
        public int FightNumber { get; private set; } = 1;
        /// <summary>Trận sắp đánh. Null khi còn đang chọn đường.</summary>
        public Encounter Encounter { get; private set; }
        public IReadOnlyList<Encounter> Paths => paths;
        public int Losses { get; private set; }
        public int MaxLosses => Abilities.LevelOf(AbilityCatalog.BloodPact) > 0 ? RunRules.PactMaxLosses : RunRules.MaxLosses;
        public int Meat { get; private set; }
        /// <summary>Món đã mua thì ô đó là null.</summary>
        public IReadOnlyList<PartDef> Shop => shop;
        public IReadOnlyList<PartDef> LootParts => lootParts;
        public IReadOnlyList<PartDef> LootGenes => lootGenes;
        public int PartPicksLeft { get; private set; }
        public int GenePicksLeft { get; private set; }

        public AbilitySet Abilities { get; } = new AbilitySet();
        public IReadOnlyList<AbilityDef> AbilityOptions => abilityOptions;
        public int AbilityRerollsLeft { get; private set; } = RunRules.AbilityRerolls;

        /// <summary>Vào tới trận cuối nhưng thua. Vẫn là thắng run.</summary>
        public bool LostFinal { get; private set; }
        public Ending? Ending { get; private set; }

        public EnemyDef StageBoss => bosses[RunRules.StageOf(FightNumber) - 1];

        public Run(int seed, RunSetup setup = null)
        {
            random = new SavedRandom(seed);
            this.setup = setup ?? new RunSetup();
            bosses = this.setup.FixedBosses
                ? new[] { EnemyCatalog.PoliceChief, EnemyCatalog.ArmoredTruck, EnemyCatalog.ScientistVaccine }
                : new[] { PickBoss(EnemyCatalog.FirstBosses), PickBoss(EnemyCatalog.SecondBosses), EnemyCatalog.Scientists[random.Next(EnemyCatalog.Scientists.Length)] };
            Abilities.HpPenalty = Body.HpPenalty;
            shop = new PartDef[Body.ShopSize];
            for (int i = 0; i < Squad.Length; i++) Squad[i] = i < 2 ? BasicZombie() : EmptyZombie();
            if (Body.StartPart != null) AddToStash(new Piece(Body.StartPart));
            BeginFight();
        }

        EnemyDef PickBoss(EnemyDef[] pool)
        {
            var fresh = pool.Where(b => !setup.AvoidBosses.Contains(b.Name)).ToList();
            return fresh[random.Next(fresh.Count)];
        }

        ZombieBuild EmptyZombie() => new ZombieBuild { NaturalSecondArm = Body.TwoArms };

        ZombieBuild BasicZombie()
        {
            var zombie = EmptyZombie();
            zombie.Sew(SewSlot.Head, PartCatalog.HeadNormal);
            zombie.Sew(SewSlot.Torso, PartCatalog.TorsoNormal);
            zombie.Sew(SewSlot.Arm, PartCatalog.ArmClaw);
            if (Body.TwoArms) zombie.Sew(SewSlot.Arm2, PartCatalog.ArmClaw);
            return zombie;
        }

        public bool HasPower(HiddenPart part) => setup.Powers.Contains(part);

        // ---------- Chọn đường ----------

        /// <summary>Chuẩn bị trận FightNumber: nhận Thịt, bày hàng mới, rồi chọn đường hoặc gặp trùm.</summary>
        void BeginFight()
        {
            Restock();
            if (RunRules.IsBossFight(FightNumber))
            {
                Encounter = Encounter.ForBoss(StageBoss, RunRules.StageOf(FightNumber), random);
                Phase = RunPhase.Sewing;
                return;
            }
            paths.Clear();
            paths.AddRange(Encounter.Paths(FightNumber, HasPower(HiddenPart.LeftLeg) ? 3 : 2, seenEncounters, random));
            AddEventToPaths();
            Encounter = null;
            Phase = RunPhase.Path;
        }

        void Restock()
        {
            // Thịt không cộng dồn.
            Meat = Body.Meat + bonusMeat + Abilities.AmountOf(AbilityCatalog.BloodPact);
            bonusMeat = 0;
            FreeRepairs = HasPower(HiddenPart.RightArm) ? 1 : 0;
            StockShop();
        }

        public bool ChoosePath(int index)
        {
            if (Phase != RunPhase.Path || index < 0 || index >= paths.Count) return false;
            Face(paths[index]);
            EventResult = "";
            if (Encounter.Event != null) seenEvents.Add(Encounter.Event.Id);
            Phase = Encounter.Event != null ? RunPhase.Event : RunPhase.Sewing;
            return true;
        }

        void Face(Encounter encounter)
        {
            Encounter = encounter;
            seenEncounters.Add(encounter.Name);
        }

        /// <summary>Năng lực Lách đi còn dùng được không.</summary>
        public bool CanEvade => HasPower(HiddenPart.RightLeg) && !evaded && Phase == RunPhase.Sewing && !Encounter.IsBoss;

        public bool Evade()
        {
            if (!CanEvade) return false;
            evaded = true;
            Face(Encounter.Replacement(Encounter, FightNumber, random));
            return true;
        }

        // ---------- Kho và khâu ----------

        /// <summary>Số bản của bộ phận này trong kho, tính cả bản đã mòn.</summary>
        public int CountOf(PartDef part) => stash.Where(s => s.Key.Part == part).Sum(s => s.Value);

        public int CountOf(Piece piece) => stash.TryGetValue(piece, out int count) ? count : 0;

        /// <summary>Kho xếp theo loại, bản mới đứng trước bản mòn.</summary>
        public List<Piece> Stash => stash.Keys.OrderBy(p => p.Part.Kind).ThenBy(p => p.Part.Id, StringComparer.Ordinal).ThenByDescending(p => p.Durability).ToList();

        /// <summary>Bản còn bền nhất của bộ phận này trong kho.</summary>
        Piece Best(PartDef part) => stash.Keys.Where(p => p.Part == part).OrderByDescending(p => p.Durability).First();

        public int ZombieCount => Squad.Count(z => !z.IsEmpty);

        /// <summary>Có được khâu con mới vào ô trống không. Vài cơ thể giới hạn số zombie.</summary>
        public bool HasRoom => ZombieCount < Body.MaxZombies;

        static int BehindOrAhead(int index) => (index + Battle.RowSize) % Battle.SlotCount;

        /// <summary>Ô này bị một con có gen Hai thân ở ô trước hoặc sau nó chiếm mất.</summary>
        public bool IsBlocked(int index) => Squad[BehindOrAhead(index)].IsWide;

        public bool CanSew(int index, SewSlot slot, PartDef part) =>
            Phase == RunPhase.Sewing && CountOf(part) > 0 && Squad[index].CanSew(slot, part) && (!Squad[index].IsEmpty || HasRoom && !IsBlocked(index)) &&
            (part.Gene != GeneEffect.TwoTorsos || Squad[BehindOrAhead(index)].IsEmpty);

        public bool Sew(int index, SewSlot slot, PartDef part) => CanSew(index, slot, part) && Sew(index, slot, Best(part));

        public bool Sew(int index, SewSlot slot, Piece piece)
        {
            if (!CanSew(index, slot, piece.Part) || CountOf(piece) == 0) return false;
            TakeFromStash(piece);
            AddToStash(Squad[index].Sew(slot, piece).ToArray());
            return true;
        }

        // Tháo tự do. GDD còn để mở câu hỏi tháo có làm hỏng một phần hay không.
        public void Unsew(int index, SewSlot slot)
        {
            if (Phase == RunPhase.Sewing) AddToStash(Squad[index].Unsew(slot).ToArray());
        }

        public void Swap(int from, int to)
        {
            if (Phase != RunPhase.Sewing) return;
            // Con hai thân chiếm cả cột, nên đổi luôn cả hai cột.
            bool columns = from % Battle.RowSize != to % Battle.RowSize && (Squad[from].IsWide || Squad[to].IsWide || IsBlocked(from) || IsBlocked(to));
            (Squad[from], Squad[to]) = (Squad[to], Squad[from]);
            if (!columns) return;
            from = BehindOrAhead(from);
            to = BehindOrAhead(to);
            (Squad[from], Squad[to]) = (Squad[to], Squad[from]);
        }

        void AddToStash(params Piece[] pieces)
        {
            foreach (var piece in pieces) stash[piece] = CountOf(piece) + 1;
        }

        void TakeFromStash(Piece piece)
        {
            if (stash[piece] == 1) stash.Remove(piece);
            else stash[piece]--;
        }

        // ---------- Ghép cấp ----------

        public bool CanMerge(PartDef part) => Phase == RunPhase.Sewing && part.Upgraded != null && CountOf(part) >= RunRules.MergeCount;

        /// <summary>Ba bản giống nhau trong kho thành một bản cấp 2 còn mới. Dùng những bản mòn nhất trước.</summary>
        public bool Merge(PartDef part)
        {
            if (!CanMerge(part)) return false;
            for (int i = 0; i < RunRules.MergeCount; i++) TakeFromStash(stash.Keys.Where(p => p.Part == part).OrderBy(p => p.Durability).First());
            AddToStash(new Piece(part.Upgraded));
            return true;
        }

        // ---------- Độ bền ----------

        /// <summary>Số lần vá không tốn Thịt còn lại trong trận này.</summary>
        public int FreeRepairs { get; private set; }

        public bool CanRepair(int index, SewSlot slot) =>
            Phase == RunPhase.Sewing && Squad[index].IsWorn(slot) && (FreeRepairs > 0 || Meat >= RunRules.RepairPrice);

        public bool Repair(int index, SewSlot slot)
        {
            if (!CanRepair(index, slot)) return false;
            if (FreeRepairs > 0)
            {
                FreeRepairs--;
                Squad[index].Repair(slot, 1);
            }
            else
            {
                Meat -= RunRules.RepairPrice;
                Squad[index].Repair(slot, Body.RepairPerMeat);
            }
            return true;
        }

        /// <summary>Bộ phận nào mòn đi vì zombie chết ở trận vừa rồi, để báo cho người chơi.</summary>
        public IReadOnlyList<string> WearNotes => wearNotes;

        /// <summary>Địch đột biến và Dao mổ làm mòn trong trận, rồi mỗi zombie đã chết mất thêm 1 độ bền ở một bộ phận ngẫu nhiên.</summary>
        void WearParts(BattleReport report)
        {
            wearNotes.Clear();
            // Tháo khéo: một con đã chết không bị mòn thêm.
            int spared = HasPower(HiddenPart.LeftArm) ? 1 : 0;
            foreach (var fighter in report.Fighters.Where(f => f.Side == Side.Player && !f.Summoned))
            {
                var zombie = Squad[fighter.StartSlot];
                foreach (var slot in ZombieBuild.AllSlots) zombie.Wear(slot, fighter.Worn[(int)slot]);
                if (!fighter.Died) continue;
                var left = ZombieBuild.AllSlots.Where(s => zombie.DurabilityOf(s) > 0).ToList();
                if (left.Count == 0 || spared-- > 0) continue;
                var worn = left[random.Next(left.Count)];
                zombie.Wear(worn, 1);
                wearNotes.Add($"{zombie[worn].Name} của {fighter.Name} " + (zombie.IsBroken(worn) ? "đã hỏng" : $"còn {zombie.DurabilityOf(worn)} độ bền"));
            }
        }

        /// <summary>Ô của zombie đang mang Nhịp đập, -1 nếu chưa chọn. Giữ nguyên qua các trận tới khi đổi.</summary>
        public int HeartSlot => heartZombie == null ? -1 : Array.IndexOf(Squad, heartZombie);

        public void SetHeart(int index)
        {
            if (Phase == RunPhase.Sewing && HasPower(HiddenPart.Heart) && Squad[index].IsComplete) heartZombie = Squad[index];
        }

        // ---------- Cửa hàng ----------

        public bool CanSell(Piece piece) =>
            Phase == RunPhase.Sewing && piece.Part != null && piece.Part.Kind != PartKind.Gene &&
            (piece.Part.Durability == 0 || piece.Durability > 0) && CountOf(piece) > 0;

        public bool Sell(Piece piece)
        {
            if (!CanSell(piece)) return false;
            TakeFromStash(piece);
            Meat += RunRules.SellPrice;
            return true;
        }

        public bool CanBuy(int shopIndex) =>
            Phase == RunPhase.Sewing && shop[shopIndex] != null && Meat >= RunRules.PriceOf(shop[shopIndex]);

        public bool Buy(int shopIndex)
        {
            if (!CanBuy(shopIndex)) return false;
            Meat -= RunRules.PriceOf(shop[shopIndex]);
            AddToStash(new Piece(shop[shopIndex]));
            shop[shopIndex] = null;
            return true;
        }

        public bool CanReroll => Phase == RunPhase.Sewing && Meat >= RunRules.RerollPrice;

        public bool Reroll()
        {
            if (!CanReroll) return false;
            Meat -= RunRules.RerollPrice;
            StockShop();
            return true;
        }

        public bool CanBuyZombie => Phase == RunPhase.Sewing && Meat >= RunRules.BasicZombiePrice && HasRoom && FirstFreeSlot >= 0;

        int FirstFreeSlot => Array.FindIndex(Enumerable.Range(0, Squad.Length).ToArray(), i => Squad[i].IsEmpty && !IsBlocked(i));

        /// <summary>Mua một zombie cơ bản vào ô trống đầu tiên. Trả về ô đó, hoặc -1 nếu không mua được.</summary>
        public int BuyZombie()
        {
            if (!CanBuyZombie) return -1;
            Meat -= RunRules.BasicZombiePrice;
            int index = FirstFreeSlot;
            Squad[index] = BasicZombie();
            return index;
        }

        void StockShop()
        {
            var goods = ShopPool();
            for (int i = 0; i < shop.Length; i++) shop[i] = goods[random.Next(goods.Count)];
        }

        List<PartDef> ShopPool() => PartCatalog.All
            .Where(p => p.Kind != PartKind.Gene && !p.NotSold && IsAvailable(p))
            .Where(p => p.Kind != PartKind.Leg || FightNumber >= RunRules.LegsFromFight)
            .Where(p => p.Kind != PartKind.Brain || FightNumber >= RunRules.BrainsFromFight)
            .ToList();

        // ---------- Trận đấu ----------

        /// <summary>Lý do chưa vào trận được, hoặc null nếu đã sẵn sàng.</summary>
        public string FightProblem
        {
            get
            {
                if (Squad.All(z => z.IsEmpty)) return "Khâu ít nhất một zombie rồi mới vào trận.";
                return Squad.Any(z => !z.IsEmpty && !z.IsComplete) ? "Có zombie còn thiếu Đầu, Thân hoặc Tay." : null;
            }
        }

        public BattleOptions BattleOptions => new BattleOptions
        {
            Abilities = Abilities, TopFrontExtraTurn = Body.TopFrontExtraTurn, HeartSlot = HeartSlot, EnemyBonusHp = Encounter?.BonusHp ?? 0, EnemyBonusDamage = Encounter?.BonusDamage ?? 0, MaxZombies = Body.MaxZombies
        };

        /// <summary>Các khả năng vừa tiến hóa ở đầu trận vừa đánh.</summary>
        public IReadOnlyList<AbilityDef> JustEvolved => justEvolved;
        readonly List<AbilityDef> justEvolved = new List<AbilityDef>();

        void EvolveAbilities()
        {
            justEvolved.Clear();
            justEvolved.AddRange(Abilities.Owned.Where(a => Abilities.CanEvolve(a, Squad)));
            foreach (var ability in justEvolved) Abilities.Evolve(ability);
        }

        /// <summary>Đánh trận hiện tại và chuyển run sang bước kế tiếp.</summary>
        public BattleReport Fight()
        {
            if (Phase != RunPhase.Sewing || FightProblem != null) throw new InvalidOperationException("Chưa vào trận được.");
            EvolveAbilities();
            var report = Battle.Run(Squad, Encounter.Slots, random.Next(), BattleOptions);
            lostLastFight = !report.Won;
            EarnDna(report.Won && !replaying ? Unlocks.DnaOf(Encounter) : 0);
            WearParts(report);
            if (report.Won) AfterWin();
            else AfterLoss();
            return report;
        }

        void AfterWin()
        {
            if (Encounter.IsFinal) Phase = RunPhase.Ending;
            else if (Encounter.BossStage < RunRules.StageCount) PrepareLoot();
            else if (setup.FinalUnlocked) BeginFinal();
            else Phase = RunPhase.Won;
        }

        void AfterLoss()
        {
            if (Encounter.IsFinal)
            {
                LostFinal = true;
                Phase = RunPhase.Won;
                return;
            }
            Losses++;
            if (Losses >= MaxLosses) Phase = RunPhase.Lost;
            // Thua trận thường thì đi tiếp tay trắng, thua trùm thì đánh lại đúng đội hình đó.
            else if (Encounter.IsBoss) Restock();
            else LeaveFight();
        }

        /// <summary>Bàn khâu mở thêm một lượt, rồi vào trận 13.</summary>
        void BeginFinal()
        {
            FightNumber = RunRules.FightCount + 1;
            Restock();
            Encounter = Encounter.ForFinal(bosses[0], bosses[1]);
            Phase = RunPhase.Sewing;
        }

        /// <summary>Rời trận vừa xong: chọn khả năng nếu tới lượt, rồi sang trận kế.</summary>
        void LeaveFight()
        {
            if (RunRules.GivesAbility(FightNumber) && AbilityPool().Count > 0)
            {
                Phase = RunPhase.Ability;
                abilityOptions.Clear();
                DrawAbilities();
            }
            else NextFight();
        }

        void NextFight()
        {
            FightNumber++;
            BeginFight();
        }

        // ---------- Kết thúc ----------

        public bool ChooseEnding(Ending ending)
        {
            if (Phase != RunPhase.Ending) return false;
            Ending = ending;
            Phase = RunPhase.Won;
            return true;
        }

        /// <summary>Xem xong một kết thúc thì được đánh lại trận cuối để xem kết thúc kia.</summary>
        public bool CanReplayFinal => Phase == RunPhase.Won && Ending != null;

        public void ReplayFinal()
        {
            if (!CanReplayFinal) return;
            Ending = null;
            replaying = true;
            BeginFinal();
        }

        // ---------- Nhặt bộ phận ----------

        /// <summary>Trận thường và trùm nhặt 1 trong 3, trận khó 2 trong 4. Có địch đột biến thì thêm 1. Trận khó và trùm cho 1 trong 2 lọ gen.</summary>
        void PrepareLoot()
        {
            Phase = RunPhase.Loot;
            int extra = Encounter.HasMutant ? 1 : 0;
            int offered = (Encounter.IsHard ? 4 : 3) + extra;
            PartPicksLeft = (Encounter.IsHard ? 2 : 1) + extra;

            lootParts.Clear();
            lootParts.AddRange(Shuffle(DropsOf(Encounter)).Take(offered));
            // Đội hình ít loại địch thì không đủ món khác nhau, lấy thêm từ các bộ phận còn lại.
            lootParts.AddRange(Shuffle(ShopPool().Except(lootParts)).Take(offered - lootParts.Count));

            lootGenes.Clear();
            if (Encounter.GivesGene)
                lootGenes.AddRange(Shuffle(GenePool()).Take(2));
            GenePicksLeft = lootGenes.Count > 0 ? 1 : 0;
        }

        /// <summary>Bác sĩ điên đã có sẵn hai tay nên Đa chi chỉ còn tật.</summary>
        List<PartDef> GenePool() => PartCatalog.All.Where(p => p.Kind == PartKind.Gene && IsAvailable(p) && !(Body.TwoArms && p.Gene == GeneEffect.ExtraArm)).ToList();

        public bool TakeLoot(PartDef part)
        {
            if (Phase != RunPhase.Loot) return false;
            if (PartPicksLeft > 0 && lootParts.Remove(part)) PartPicksLeft--;
            else if (GenePicksLeft > 0 && lootGenes.Remove(part)) GenePicksLeft--;
            else return false;

            AddToStash(new Piece(part));
            if (PartPicksLeft == 0 && GenePicksLeft == 0) LeaveFight();
            return true;
        }

        public void SkipLoot()
        {
            if (Phase == RunPhase.Loot) LeaveFight();
        }

        // ---------- Chọn khả năng ----------

        bool AfterBoss => RunRules.IsBossFight(FightNumber);

        int WeightOf(AbilityDef ability) => RunRules.WeightOf(ability.Tier, AfterBoss);

        /// <summary>Thẻ chưa có hoặc còn lên cấp được. Vừa thua thì chỉ ra thẻ Thường, vừa hạ trùm thì không ra thẻ Thường.</summary>
        List<AbilityDef> AbilityPool() => AbilityCatalog.All
            .Where(a => a != AbilityCatalog.BloodPact || Losses == 0)
            .Where(a => Abilities.CanTake(a) && WeightOf(a) > 0 && (!lostLastFight || a.Tier == AbilityTier.Common))
            .ToList();

        void DrawAbilities()
        {
            // Đổi thẻ thì ưu tiên thẻ chưa thấy, thiếu mới lấy lại thẻ cũ.
            var seen = abilityOptions.ToList();
            abilityOptions.Clear();
            DrawFrom(AbilityPool().Except(seen).ToList());
            DrawFrom(seen);

            // Ít nhất một thẻ dùng được ngay với bầy hiện tại.
            if (abilityOptions.Any(IsUseful)) return;
            var useful = AbilityPool().FirstOrDefault(IsUseful);
            if (useful != null) abilityOptions[abilityOptions.Count - 1] = useful;
        }

        bool IsUseful(AbilityDef ability) => Squad.Any(ability.Helps);

        void DrawFrom(List<AbilityDef> pool)
        {
            while (abilityOptions.Count < RunRules.AbilityOptions && pool.Count > 0)
            {
                int roll = random.Next(pool.Sum(WeightOf));
                var picked = pool.First(a => (roll -= WeightOf(a)) < 0);
                pool.Remove(picked);
                abilityOptions.Add(picked);
            }
        }

        /// <summary>Đổi thẻ chỉ có ích khi còn thẻ khác để ra.</summary>
        public bool CanRerollAbilities =>
            Phase == RunPhase.Ability && AbilityRerollsLeft > 0 && AbilityPool().Count > abilityOptions.Count;

        public bool RerollAbilities()
        {
            if (!CanRerollAbilities) return false;
            AbilityRerollsLeft--;
            DrawAbilities();
            return true;
        }

        public bool TakeAbility(AbilityDef ability)
        {
            if (Phase != RunPhase.Ability || !abilityOptions.Contains(ability)) return false;
            Abilities.Add(ability);
            NextFight();
            return true;
        }

        public void SkipAbility()
        {
            if (Phase != RunPhase.Ability) return;
            bonusMeat = RunRules.SkipAbilityMeat;
            NextFight();
        }

        List<PartDef> Shuffle(IEnumerable<PartDef> parts) => parts.OrderBy(_ => random.Next()).ToList();
    }
}
