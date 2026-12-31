using System;
using System.Collections.Generic;
using System.Linq;

namespace KeKhauXac.Core
{
    public enum Side { Player, Enemy }

    /// <summary>Một con trên sân trong lúc đánh.</summary>
    public sealed class Fighter
    {
        public int Id;
        public string Name;
        public Side Side;
        /// <summary>0-2 là hàng trước, 3-5 là hàng sau, từ trên xuống.</summary>
        public int Slot;
        /// <summary>Ô lúc vào trận. Slot có thể đổi vì Tay móc và Chân lò xo.</summary>
        public int StartSlot;
        public int MaxHp;
        public int Hp;
        public int Armor;
        public int MinDamage = 1;
        public int Regen;
        public TurnOrder Order = TurnOrder.Normal;
        public bool DodgeFirstHit;
        /// <summary>Loại địch, null nếu là zombie của người chơi.</summary>
        public EnemyDef Enemy;
        /// <summary>Được gọi vào giữa trận, không có mặt từ đầu.</summary>
        public bool Summoned;
        /// <summary>Số lượt thêm mỗi vòng, có cả khi đầu không ra đòn theo lượt.</summary>
        public int ExtraTurns;
        /// <summary>Khả năng Bầy đói: ra đòn thêm một lần khi đến lượt.</summary>
        public bool Hungry;
        /// <summary>Tật của gen Hai đầu: đòn đầu tiên mỗi vòng chọn mục tiêu ngẫu nhiên.</summary>
        public bool Confused;
        public readonly HashSet<Trigger> Triggers = new HashSet<Trigger>();
        public readonly List<Strike> Strikes = new List<Strike>();

        // Số liệu cho bảng sau trận
        public int Activations;
        public int DamageDealt;
        public int HealingDone;
        /// <summary>Gục vì đòn đánh, không phải vì mất máu dần.</summary>
        public bool KilledByStrike;
        /// <summary>Đã gục ít nhất một lần trong trận, kể cả khi sau đó sống lại.</summary>
        public bool Died;
        /// <summary>Zombie lúc vào trận, để vẽ lại đúng như khi đó. Null nếu là địch.</summary>
        public ZombieBuild Build;
        /// <summary>Độ bền đã mất trong trận, theo SewSlot.</summary>
        public readonly int[] Worn = new int[ZombieBuild.AllSlots.Length];

        /// <summary>Zombie lúc hết trận: như Build nhưng đã trừ độ bền.</summary>
        public ZombieBuild WornBuild()
        {
            var build = Build.Clone();
            foreach (var slot in ZombieBuild.AllSlots) build.Wear(slot, Worn[(int)slot]);
            return build;
        }

        internal int ActivationsThisRound;
        internal bool HadTurn;
        internal bool Dodged;
        internal bool HeartReady;
        internal bool Restitched;
        internal bool HeadLost;
        /// <summary>Combo Đội phá cửa: còn chặn được mấy đòn.</summary>
        internal int Blocks;
        /// <summary>Combo làm Đầu có điều kiện ra đòn 2 lần mỗi khi kích hoạt.</summary>
        internal bool Repeats;
        internal bool DrinksBlood;
        internal int HealBonus;
        internal BrainEffect[] Brains = new BrainEffect[0];
        /// <summary>Kẻ ra đòn cuối cùng trúng con này.</summary>
        internal Fighter LastHitBy;
        /// <summary>Máu mất thêm cuối mỗi vòng vì Tay thối và Bom dịch hạch.</summary>
        internal int Bleed;
        internal bool HasSplit;
        internal bool Wide, Guards, Parasite, CannotHeal, Splits, Unstable, ExtraFirstRound, JumpsAfterStrike;
        internal int DeathSting;
        /// <summary>Địch vừa bị con này đánh, và thứ tự của đòn đó trong trận.</summary>
        internal Fighter LastVictim;
        internal int LastStrikeOrder;
        /// <summary>Đòn yếu đi vì bị Tay cưa.</summary>
        internal int Weakened;
        readonly HashSet<SewSlot> usedUpgrades = new HashSet<SewSlot>();
        AbilitySet abilities;
        // Zombie lúc này: đã trừ độ bền và gỡ những phần bị vô hiệu.
        ZombieBuild body;

        public bool Alive => Hp > 0;
        public bool IsFront => Slot < Battle.RowSize;
        /// <summary>Con có gen Hai thân đứng ở cả hai hàng.</summary>
        internal bool InRow(bool front) => Wide || IsFront == front;
        internal bool Occupies(int slot) => Slot == slot || (Wide && Slot % Battle.RowSize == slot % Battle.RowSize);
        internal bool DoubleFirstTurn => body != null && body.WorkingHeads.Any(h => h.DoubleFirstTurn);
        internal IReadOnlyList<ComboDef> Combos => body.Combos;
        internal int GeneCount => body == null ? 0 : new[] { SewSlot.Gene1, SewSlot.Gene2 }.Count(s => body[s] != null);

        public static Fighter From(ZombieBuild build, int slot, BattleOptions options)
        {
            var fighter = new Fighter
            {
                Name = build.Name, Side = Side.Player, Slot = slot, StartSlot = slot,
                Build = build.Clone(), body = build.Clone(), abilities = options.Abilities,
                Order = build.Order,
                Hungry = options.Abilities.IsHungry(build),
                ExtraTurns = options.TopFrontExtraTurn && slot == 0 ? 1 : 0,
                HeartReady = options.HeartSlot == slot
            };
            fighter.Refresh();
            fighter.Hp = fighter.MaxHp;
            return fighter;
        }

        /// <summary>Tính lại mọi thứ phụ thuộc vào các bộ phận còn hoạt động. Thứ tự hành động thì đợi đầu vòng sau.</summary>
        void Refresh()
        {
            MaxHp = abilities.MaxHpOf(body, StartSlot);
            Hp = Math.Min(Hp, MaxHp);
            HeadLost = body.HeadLost;
            Brains = body.Brains;
            Armor = body.Torsos.Sum(t => t.Armor);
            Regen = body.Torsos.Sum(t => t.Regen);
            DeathSting = body.Torsos.Sum(t => t.DeathSting);
            Guards = body.Torsos.Any(t => t.Guards);
            DodgeFirstHit = body.WorkingLegs.Any(l => l.DodgeFirstHit);
            ExtraFirstRound = body.WorkingLegs.Any(l => l.ExtraFirstRound);
            JumpsAfterStrike = body.WorkingLegs.Any(l => l.JumpsAfterStrike);
            Confused = body.HasGene(GeneEffect.TwoHeads);
            Wide = body.IsWide;
            Parasite = body.HasGene(GeneEffect.Parasite);
            CannotHeal = body.HasGene(GeneEffect.Hybrid);
            Splits = body.HasGene(GeneEffect.Split);
            Unstable = body.HasGene(GeneEffect.Unstable);
            Repeats = ComboCatalog.AmountOn(body, ComboEffect.Repeat) > 0;
            DrinksBlood = ComboCatalog.AmountOn(body, ComboEffect.DrinkBlood) > 0;
            HealBonus = ComboCatalog.AmountOn(body, ComboEffect.HealMore);
            Triggers.Clear();
            Triggers.UnionWith(body.Triggers);
            Strikes.Clear();
            Strikes.AddRange(body.StrikesWith(abilities));
        }

        public static Fighter From(EnemyDef enemy, int slot, int maxHp)
        {
            var fighter = new Fighter
            {
                Name = enemy.Name, Enemy = enemy, Side = Side.Enemy, Slot = slot, StartSlot = slot, MaxHp = maxHp, Hp = maxHp,
                Armor = enemy.Armor, MinDamage = enemy.MinDamage, ExtraTurns = enemy.TurnsPerRound - 1,
                Guards = enemy.Guards, Regen = enemy.Regen, DodgeFirstHit = enemy.DodgeFirstHit
            };
            fighter.Triggers.Add(Trigger.OnTurn);
            fighter.Strikes.AddRange(enemy.Strikes);
            return fighter;
        }

        /// <summary>Các đòn của một lần kích hoạt. Zombie dùng mọi Tay, địch có nhiều đòn thì chỉ dùng một.</summary>
        internal List<Strike> StrikesNow(int round)
        {
            if (Enemy == null) return Strikes.ToList();
            int index = Enemy.ShiftEveryHp > 0 ? (MaxHp - Hp) / Enemy.ShiftEveryHp : Enemy.ShiftEveryRound ? Math.Max(0, round - 1) : 0;
            return new List<Strike> { Strikes[index % Strikes.Count] };
        }

        /// <summary>Ô bị hại khi địch nhắm vào loại này. Có hai cái cùng loại thì cái mọc thêm bị trước. Null nếu không còn gì.</summary>
        internal SewSlot? SlotToBreak(PartKind kind)
        {
            foreach (var slot in BreakOrder)
                if (ZombieBuild.KindOf(slot) == kind && body.Works(slot)) return slot;
            return null;
        }

        static readonly SewSlot[] BreakOrder = { SewSlot.Head2, SewSlot.Head, SewSlot.Arm2, SewSlot.Arm, SewSlot.Leg, SewSlot.Brain2, SewSlot.Brain, SewSlot.Gene2, SewSlot.Gene1 };

        /// <summary>Các ô còn độ bền để mất.</summary>
        internal List<SewSlot> WearableSlots => BreakOrder.Where(s => body.DurabilityOf(s) > 0).ToList();

        /// <summary>Trừ độ bền, giữ nguyên sau trận. Trả về độ bền còn lại.</summary>
        internal int Wear(SewSlot slot, int amount)
        {
            Worn[(int)slot] += body.Wear(slot, amount);
            Refresh();
            return body.DurabilityOf(slot);
        }

        /// <summary>Vô hiệu một phần tới hết trận, không mất độ bền. Tắt gen thì phần mọc thêm cũng ngừng.</summary>
        internal void Disable(SewSlot slot)
        {
            body.Unsew(slot);
            Refresh();
        }

        /// <summary>Tật của gen Bất ổn: Đầu đang dùng biến thành loại khác. Đầu đã hỏng thì thôi.</summary>
        internal bool ChangeHead(Random random)
        {
            if (!body.Works(SewSlot.Head)) return false;
            var others = PartCatalog.All.Where(p => p.Kind == PartKind.Head && p != body[SewSlot.Head].Base).ToList();
            var head = others[random.Next(others.Count)];
            body.ReplaceHead(head);
            Build.ReplaceHead(head);
            Refresh();
            return true;
        }

        /// <summary>Đầu cấp 2 hợp với lần kích hoạt này mà chưa dùng thì được ra đòn thêm một lần.</summary>
        internal bool UseUpgradedHead(Trigger trigger)
        {
            if (body == null) return false;
            foreach (var slot in new[] { SewSlot.Head, SewSlot.Head2 })
                if (body.Works(slot) && body[slot].IsUpgraded && body[slot].Trigger == trigger && usedUpgrades.Add(slot)) return true;
            return false;
        }

        internal void StartRound()
        {
            ActivationsThisRound = 0;
            // Đổi thứ tự ngay giữa vòng thì con vừa đi xong sẽ được đi thêm lượt.
            if (body != null) Order = body.Order;
        }
    }

    public enum BattleEventType { RoundStart, Activate, Hit, Dodge, Heal, Fatigue, Death, Summon, Ability, Revive, PartBroken, PartWorn, Block, Combo, Tool, BloodDraw, Move, HeadChange, Burst }

    public sealed class BattleEvent
    {
        public BattleEventType Type;
        /// <summary>Con gây ra sự kiện, null nếu do luật chung.</summary>
        public Fighter Actor;
        public Fighter Target;
        public Trigger Trigger;
        /// <summary>Khả năng gây ra sự kiện, chỉ có ở sự kiện Ability.</summary>
        public AbilityDef Ability;
        // Ở sự kiện Move, Amount là ô mới của Target.
        /// <summary>Loại bộ phận và ô vừa hỏng hoặc mòn, chỉ có ở sự kiện PartBroken và PartWorn. Amount là độ bền còn lại.</summary>
        public PartKind Part;
        public SewSlot Slot;
        /// <summary>Combo Target mang vào trận, chỉ có ở sự kiện Combo.</summary>
        public ComboDef Combo;
        public int Amount;
        /// <summary>Máu của Target ngay sau sự kiện này.</summary>
        public int HpAfter;
        /// <summary>Máu tối đa của Target lúc đó, có thể giảm khi mất gen.</summary>
        public int MaxHpAfter;
        public int Round;
        /// <summary>Các sự kiện cùng Group xảy ra cùng lúc, ví dụ bom trúng cả hàng.</summary>
        public int Group;
    }

    public sealed class BattleReport
    {
        public bool Won;
        public int Rounds;
        public List<Fighter> Fighters;
        public List<BattleEvent> Events;
    }

    /// <summary>Những gì của run ảnh hưởng tới trận: khả năng, cơ thể, năng lực gốc.</summary>
    public sealed class BattleOptions
    {
        public AbilitySet Abilities = AbilitySet.None;
        /// <summary>Luật của Võ sĩ: zombie ở ô trên cùng hàng trước ra đòn thêm 1 lần mỗi vòng.</summary>
        public bool TopFrontExtraTurn;
        /// <summary>Ô của zombie được Nhịp đập, -1 là không có.</summary>
        public int HeartSlot = -1;
        /// <summary>Máu cộng thêm cho địch thường.</summary>
        public int EnemyBonusHp;
        /// <summary>Sát thương cộng thêm cho mọi đòn của địch.</summary>
        public int EnemyBonusDamage;
        /// <summary>Số zombie tối đa trên sân, tính cả Zombie mồi được gọi ra.</summary>
        public int MaxZombies = Battle.SlotCount;
    }

    /// <summary>
    /// Mô phỏng trọn một trận theo mục 3 của GDD. Không phụ thuộc Unity: chạy xong mới đưa
    /// danh sách sự kiện cho giao diện phát lại, nên cùng seed thì luôn ra cùng kết quả.
    /// </summary>
    public sealed class Battle
    {
        public const int RowSize = 3;
        public const int SlotCount = 6;
        public const int MaxActivationsPerRound = 5;
        public const int FatigueStartRound = 11;
        /// <summary>Nhà khoa học dùng dụng cụ và khâu lại đệ mỗi 3 vòng.</summary>
        public const int ScientistEvery = 3;
        /// <summary>Độ bền mất khi trúng đòn của địch đột biến.</summary>
        public const int MutantWear = 2;
        const int LastRestitchRound = 9;

        readonly List<Fighter> fighters = new List<Fighter>();
        readonly List<BattleEvent> events = new List<BattleEvent>();
        readonly Queue<(Fighter fighter, Trigger trigger)> pending = new Queue<(Fighter, Trigger)>();
        readonly Random random;
        readonly BattleOptions options;
        int round;
        int strikeOrder;
        /// <summary>Địch vừa đánh trúng bầy, cho Não báo thù.</summary>
        Fighter lastAttacker;
        int group;
        int revivesLeft;
        int linksThisRound;
        /// <summary>Đang gỡ con chết ở mấy tầng. Mồi chỉ được gọi ra khi đã gỡ xong hết.</summary>
        int removing;
        readonly Queue<(Fighter source, int level)> baits = new Queue<(Fighter, int)>();

        AbilitySet Abilities => options.Abilities;

        Battle(IEnumerable<Fighter> all, BattleOptions options, int seed)
        {
            this.options = options;
            revivesLeft = Abilities.AmountOf(AbilityCatalog.RiseAgain);
            random = new Random(seed);
            // Thứ tự này cũng là thứ tự ưu tiên: bên người chơi trước, từ trên xuống, hàng trước rồi hàng sau.
            fighters.AddRange(all.OrderBy(f => f.Side).ThenBy(f => f.Slot));
            for (int i = 0; i < fighters.Count; i++) fighters[i].Id = i;
        }

        public static BattleReport Run(IReadOnlyList<ZombieBuild> squad, IReadOnlyList<EnemyDef> enemies, int seed, AbilitySet abilities) =>
            Run(squad, enemies, seed, new BattleOptions { Abilities = abilities });

        /// <summary>Các ô trống hoặc chưa khâu xong được bỏ qua.</summary>
        public static BattleReport Run(IReadOnlyList<ZombieBuild> squad, IReadOnlyList<EnemyDef> enemies, int seed, BattleOptions options = null)
        {
            options = options ?? new BattleOptions();
            var all = new List<Fighter>();
            for (int i = 0; i < squad.Count; i++)
                if (squad[i] != null && squad[i].IsComplete) all.Add(Fighter.From(squad[i], i, options));
            for (int i = 0; i < enemies.Count; i++)
                if (enemies[i] != null) all.Add(Fighter.From(enemies[i], i, enemies[i].MaxHpWith(options.EnemyBonusHp)));
            return new Battle(all, options, seed).Run();
        }

        BattleReport Run()
        {
            foreach (var fighter in Alive(Side.Player).Where(f => f.Unstable).ToList())
                if (fighter.ChangeHead(random)) Emit(BattleEventType.HeadChange, null, fighter, 0);
            StartCombos();
            StartEffects();

            while (!IsOver)
            {
                round++;
                linksThisRound = 0;
                foreach (var fighter in fighters) fighter.StartRound();
                Emit(BattleEventType.RoundStart, null, null, 0);

                PlayPhase(TurnOrder.First);
                PlayPhase(TurnOrder.Normal);
                PlayPhase(TurnOrder.Last);
                EndRound();
            }

            return new BattleReport
            {
                // Hai bên cùng chết hết tính là thua.
                Won = Alive(Side.Player).Any(),
                Rounds = round,
                Fighters = fighters,
                Events = events
            };
        }

        /// <summary>Báo các combo mang vào trận. Gen Bất ổn đổi Đầu xong mới tính.</summary>
        void StartCombos()
        {
            foreach (var fighter in Alive(Side.Player))
                foreach (var combo in fighter.Combos)
                {
                    if (combo.Effect == ComboEffect.Block) fighter.Blocks += combo.Amount;
                    Emit(BattleEventType.Combo, null, fighter, 0);
                    events[events.Count - 1].Combo = combo;
                }
        }

        /// <summary>Xếp hàng một Đầu có điều kiện vừa kích hoạt.</summary>
        void Trip(Fighter fighter, Trigger trigger)
        {
            if (!fighter.Triggers.Contains(trigger)) return;
            pending.Enqueue((fighter, trigger));
            if (fighter.Repeats) pending.Enqueue((fighter, trigger));
        }

        void StartEffects()
        {
            foreach (var fighter in fighters) Trip(fighter, Trigger.OnBattleStart);
            ResolvePending();
        }

        bool IsOver => !Alive(Side.Player).Any() || !Alive(Side.Enemy).Any();

        IEnumerable<Fighter> Alive(Side side) => fighters.Where(f => f.Side == side && f.Alive);

        /// <summary>Hai bên thay phiên, mỗi lần một con. Con chỉ có đầu theo điều kiện thì không có lượt.</summary>
        void PlayPhase(TurnOrder order)
        {
            var players = TurnQueue(Side.Player, order);
            var enemies = TurnQueue(Side.Enemy, order);
            bool playerTurn = true;
            while (!IsOver)
            {
                var next = NextAlive(playerTurn ? players : enemies) ?? NextAlive(playerTurn ? enemies : players);
                if (next == null) return;
                TakeTurn(next);
                playerTurn = next.Side == Side.Enemy;
            }
        }

        /// <summary>Lượt thêm xếp sau lượt thường của cả bên.</summary>
        Queue<Fighter> TurnQueue(Side side, TurnOrder order)
        {
            var acting = Alive(side).Where(f => f.Order == order).ToList();
            var queue = new Queue<Fighter>(acting.Where(f => f.Triggers.Contains(Trigger.OnTurn)));
            foreach (var fighter in acting)
                for (int i = fighter.ExtraFirstRound && round == 1 ? -1 : 0; i < fighter.ExtraTurns; i++) queue.Enqueue(fighter);
            return queue;
        }

        static Fighter NextAlive(Queue<Fighter> queue)
        {
            while (queue.Count > 0)
            {
                var fighter = queue.Dequeue();
                if (fighter.Alive) return fighter;
            }
            return null;
        }

        void TakeTurn(Fighter fighter)
        {
            int times = fighter.DoubleFirstTurn && !fighter.HadTurn ? 2 : 1;
            if (fighter.Hungry) times++;
            fighter.HadTurn = true;
            for (int i = 0; i < times; i++)
            {
                pending.Enqueue((fighter, Trigger.OnTurn));
                ResolvePending();
            }
        }

        /// <summary>Chạy lần lượt từng kích hoạt đang chờ. Kích hoạt mới sinh ra xếp vào cuối hàng.</summary>
        void ResolvePending()
        {
            while (pending.Count > 0 && !IsOver)
            {
                var (fighter, trigger) = pending.Dequeue();
                Activate(fighter, trigger);
            }
            pending.Clear();
        }

        void Activate(Fighter actor, Trigger trigger)
        {
            // Chỉ Đầu trùm đầu được ra đòn khi đã chết.
            if ((!actor.Alive && trigger != Trigger.OnDeath) || actor.ActivationsThisRound >= MaxActivationsPerRound) return;
            bool randomTarget = actor.HeadLost || (actor.Confused && actor.ActivationsThisRound == 0);
            actor.ActivationsThisRound++;
            actor.Activations++;
            Emit(BattleEventType.Activate, actor, null, 0, trigger);
            LinkNerves(actor, trigger);

            foreach (var strike in actor.StrikesNow(round))
                for (int hit = 0; hit < strike.Hits; hit++)
                    Resolve(actor, strike, randomTarget);
            if ((actor.Alive || trigger == Trigger.OnDeath) && actor.UseUpgradedHead(trigger)) pending.Enqueue((actor, trigger));
            if (actor.Alive && actor.JumpsAfterStrike && !actor.Wide) Jump(actor);
        }

        /// <summary>Khả năng Thần kinh chung: con ở ô bên cạnh cùng hàng ra đòn theo, ưu tiên con phía trên.</summary>
        void LinkNerves(Fighter actor, Trigger trigger)
        {
            if (actor.Side != Side.Player || trigger == Trigger.OnTurn || linksThisRound >= Abilities.AmountOf(AbilityCatalog.NerveLink)) return;
            var neighbour = Alive(Side.Player).FirstOrDefault(f => f != actor && f.IsFront == actor.IsFront && Math.Abs(f.Slot - actor.Slot) == 1);
            if (neighbour == null) return;
            linksThisRound++;
            EmitAbility(AbilityCatalog.NerveLink, neighbour);
            pending.Enqueue((neighbour, trigger));
        }

        void Jump(Fighter actor)
        {
            int other = (actor.Slot + RowSize) % SlotCount;
            if (IsFree(actor.Side, other)) MoveTo((actor, other));
        }

        /// <summary>Ô của đệ đã gục được để dành, vì Nhà khoa học còn khâu lại nó.</summary>
        bool IsFree(Side side, int slot) =>
            !fighters.Any(f => f.Side == side && (f.Alive ? f.Occupies(slot) : f.Slot == slot && f.Enemy != null && f.Enemy.IsMinion));

        void MoveTo(params (Fighter fighter, int slot)[] moves)
        {
            group++;
            foreach (var (fighter, slot) in moves)
            {
                fighter.Slot = slot;
                Emit(BattleEventType.Move, null, fighter, slot);
            }
            SortFighters();
        }

        /// <summary>Danh sách luôn theo thứ tự ưu tiên: bên người chơi trước, rồi theo ô.</summary>
        void SortFighters()
        {
            var sorted = fighters.OrderBy(f => f.Side).ThenBy(f => f.Slot).ThenBy(f => f.Id).ToList();
            fighters.Clear();
            fighters.AddRange(sorted);
        }

        /// <summary>Tay móc: kéo lên ô trống hàng trước, hết chỗ thì đổi chỗ với con đang đứng trước.</summary>
        void Pull(Fighter target)
        {
            int ahead = target.Slot - RowSize;
            var fronts = new[] { ahead }.Concat(Enumerable.Range(0, RowSize).Where(s => s != ahead)).ToList();
            int free = fronts.FindIndex(s => IsFree(target.Side, s));
            if (free >= 0)
            {
                MoveTo((target, fronts[free]));
                return;
            }
            var swapped = fronts.Select(s => Alive(target.Side).FirstOrDefault(f => f.Slot == s)).FirstOrDefault(f => f != null);
            if (swapped != null) MoveTo((target, swapped.Slot), (swapped, target.Slot));
        }

        /// <summary>Thân lính hay Lính khiên đứng trước thì nhận đòn thay con ngay sau nó.</summary>
        Fighter GuardOf(Fighter target)
        {
            if (target.IsFront || target.Wide) return target;
            return Alive(target.Side).FirstOrDefault(f => f.Guards && f.IsFront && f.Slot == target.Slot - RowSize) ?? target;
        }

        void Resolve(Fighter actor, Strike strike, bool randomTarget)
        {
            if (strike.IsDig)
            {
                baits.Enqueue((actor, strike.Amount));
                CallBaits();
                return;
            }

            var marked = new HashSet<Fighter>();
            var targets = PickTargets(actor, strike, randomTarget, marked);
            if (strike.IsAttack) targets = targets.Select(GuardOf).Distinct().ToList();
            if (targets.Count == 0) return;
            group++;

            if (strike.IsHeal)
            {
                foreach (var target in targets) Heal(actor, target, strike.Amount);
                return;
            }

            int boost = actor.Side == Side.Enemy ? Alive(Side.Enemy).Where(f => f != actor).Select(f => f.Enemy.Rally).DefaultIfEmpty(0).Max() + options.EnemyBonusDamage : 0;
            var hit = new List<Fighter>();
            foreach (var target in targets)
            {
                if (target.DodgeFirstHit && !target.Dodged)
                {
                    target.Dodged = true;
                    Emit(BattleEventType.Dodge, actor, target, 0);
                    continue;
                }
                if (target.Blocks > 0)
                {
                    target.Blocks--;
                    Emit(BattleEventType.Block, actor, target, 0);
                    continue;
                }
                int amount = strike.Amount + boost + (marked.Contains(target) ? 1 : 0);
                if (actor.Weakened > 0) amount = Math.Max(Math.Min(1, amount), amount - actor.Weakened);
                int damage = Damage(actor, target, amount);
                if ((actor.Parasite || actor.DrinksBlood) && damage > 0 && actor.Alive && actor.Hp < actor.MaxHp) Heal(actor, actor, damage);
                target.Bleed += strike.Bleed;
                target.Weakened += strike.Weaken;
                hit.Add(target);
            }

            foreach (var target in hit)
            {
                if (!target.Alive) continue;
                if (actor.Enemy?.Breaks is PartKind kind) BreakPart(actor, target, kind);
                if (actor.Enemy != null && actor.Enemy.Corrodes > 0) Corrode(actor, target);
                Trip(target, Trigger.OnHit);
            }
            RemoveDead(hit);
            if (strike.Pulls)
                foreach (var target in hit)
                    if (target.Alive && !target.IsFront) Pull(target);
        }

        /// <summary>Trả về sát thương thật sự gây ra.</summary>
        int Damage(Fighter actor, Fighter target, int amount)
        {
            int damage = Math.Min(target.Hp, Math.Max(target.MinDamage, amount - target.Armor));
            target.Hp -= damage;
            target.KilledByStrike = !target.Alive;
            // Xác địch nổ trúng phe nó thì không tính vào bảng số liệu.
            if (actor.Side != target.Side) actor.DamageDealt += damage;
            target.LastHitBy = actor;
            if (target.Side == Side.Player) lastAttacker = actor;
            actor.LastVictim = target;
            actor.LastStrikeOrder = ++strikeOrder;
            Emit(BattleEventType.Hit, actor, target, damage);
            return damage;
        }

        void Heal(Fighter healer, Fighter target, int amount)
        {
            if (target.CannotHeal) return;
            if (healer != null) amount += healer.HealBonus;
            int healed = Math.Min(amount, target.MaxHp - target.Hp);
            target.Hp += healed;
            if (healer != null) healer.HealingDone += healed;
            Emit(BattleEventType.Heal, healer, target, healed);
            // Con vừa đi hồi máu thì không tự kích hoạt mình.
            if (healed > 0)
                foreach (var ally in Alive(target.Side))
                    if (ally != target && ally != healer) Trip(ally, Trigger.OnAllyHealed);
        }

        /// <summary>Mất máu không do đòn đánh nên giáp và né không có tác dụng.</summary>
        void Drain(Fighter target, int amount)
        {
            int lost = Math.Min(target.Hp, amount);
            target.Hp -= lost;
            target.KilledByStrike = false;
            Emit(BattleEventType.Fatigue, null, target, lost);
        }

        void BreakPart(Fighter actor, Fighter target, PartKind kind)
        {
            if (!(target.SlotToBreak(kind) is SewSlot slot)) return;
            if (kind == PartKind.Gene) DisablePart(actor, target, slot);
            else WearPart(actor, target, slot, MutantWear);
        }

        /// <summary>Kẻ phun axit: một bộ phận ngẫu nhiên còn dùng được bị mòn.</summary>
        void Corrode(Fighter actor, Fighter target)
        {
            var slots = target.WearableSlots;
            if (slots.Count > 0) WearPart(actor, target, slots[random.Next(slots.Count)], actor.Enemy.Corrodes);
        }

        void WearPart(Fighter actor, Fighter target, SewSlot slot, int amount)
        {
            int left = target.Wear(slot, amount);
            EmitPart(left == 0 ? BattleEventType.PartBroken : BattleEventType.PartWorn, actor, target, slot, left);
        }

        void DisablePart(Fighter actor, Fighter target, SewSlot slot)
        {
            target.Disable(slot);
            EmitPart(BattleEventType.PartBroken, actor, target, slot, 0);
        }

        void EmitPart(BattleEventType type, Fighter actor, Fighter target, SewSlot slot, int left)
        {
            Emit(type, actor, target, left);
            events[events.Count - 1].Part = ZombieBuild.KindOf(slot);
            events[events.Count - 1].Slot = slot;
        }

        /// <summary>Gỡ hết con đã chết khỏi sân trước, rồi mới xếp hàng các hiệu ứng chạy khi có con chết.</summary>
        void RemoveDead(IEnumerable<Fighter> candidates)
        {
            var dead = candidates.Where(f => !f.Alive).Distinct().ToList();
            if (dead.Count == 0) return;
            DrawBlood(dead);
            removing++;
            foreach (var fighter in dead)
            {
                fighter.Died = true;
                Emit(BattleEventType.Death, null, fighter, 0);
            }
            foreach (var fighter in dead)
            {
                Trip(fighter, Trigger.OnDeath);
                foreach (var other in fighters.Where(f => f.Alive)) Trip(other, other.Side == fighter.Side ? Trigger.OnAllyDeath : Trigger.OnEnemyDeath);
            }
            foreach (var fighter in dead)
            {
                if (fighter.Side == Side.Enemy)
                {
                    Burst(fighter);
                    RunEnemyDeathAbilities(fighter);
                }
                else
                {
                    HealBosses();
                    RunDeathAbilities(fighter);
                }
            }
            // Mỗi con chỉ tách một lần mỗi trận, và chỉ khi không sống lại.
            foreach (var fighter in dead.Where(f => !f.Alive && f.Splits && !f.HasSplit))
            {
                fighter.HasSplit = true;
                baits.Enqueue((fighter, 1));
                baits.Enqueue((fighter, 1));
            }
            if (--removing == 0) CallBaits();
        }

        /// <summary>Trận cuối: Nhà khoa học hết máu mà còn đệ đứng thì đệ nhiều máu nhất gục thay.</summary>
        void DrawBlood(List<Fighter> dead)
        {
            var scientist = dead.FirstOrDefault(f => f.Enemy != null && f.Enemy.IsStitcher);
            var minion = Alive(Side.Enemy).Where(f => f.Enemy.IsMinion).OrderByDescending(f => f.Hp).FirstOrDefault();
            if (scientist == null || minion == null) return;
            scientist.Hp = Math.Min(scientist.MaxHp, minion.Hp);
            minion.Hp = 0;
            dead.Remove(scientist);
            dead.Add(minion);
            group++;
            Emit(BattleEventType.BloodDraw, minion, scientist, scientist.Hp);
        }

        void HealBosses()
        {
            foreach (var boss in Alive(Side.Enemy).Where(f => f.Enemy.HealOnZombieDeath > 0 && f.Hp < f.MaxHp).ToList())
            {
                group++;
                Heal(boss, boss, boss.Enemy.HealOnZombieDeath);
            }
        }

        /// <summary>Khả năng chạy khi một zombie của người chơi chết: Ngòi nổ, Tang lễ, Nhịp đập, rồi Dậy lần nữa.</summary>
        void RunDeathAbilities(Fighter dead)
        {
            var killer = dead.LastHitBy;
            if (dead.DeathSting > 0 && dead.KilledByStrike && killer != null && killer.Alive)
            {
                group++;
                Drain(killer, dead.DeathSting);
                RemoveDead(new[] { killer });
            }

            var row = FrontRowOf(Side.Enemy);
            int fuseLevel = Abilities.LevelOf(AbilityCatalog.Fuse);
            if (fuseLevel > 0 && row.Count > 0)
            {
                if (fuseLevel == 1) row = row.Take(1).ToList();
                EmitAbility(AbilityCatalog.Fuse, dead);
                foreach (var target in row) Damage(dead, target, Abilities.AmountOf(AbilityCatalog.Fuse));
                RemoveDead(row);
            }

            var hurt = Alive(Side.Player).Where(f => f.Hp < f.MaxHp && !f.CannotHeal).OrderBy(f => f.Hp).FirstOrDefault();
            if (Abilities.LevelOf(AbilityCatalog.Funeral) > 0 && hurt != null)
            {
                EmitAbility(AbilityCatalog.Funeral, dead);
                Heal(null, hurt, Abilities.AmountOf(AbilityCatalog.Funeral));
            }

            if (dead.HeartReady)
            {
                dead.HeartReady = false;
                Revive(null, dead, Math.Max(1, dead.MaxHp / 2));
            }
            else if (revivesLeft > 0)
            {
                revivesLeft--;
                EmitAbility(AbilityCatalog.RiseAgain, dead);
                Revive(null, dead, Abilities.IsEvolved(AbilityCatalog.RiseAgain) ? dead.MaxHp : 1);
            }
        }

        /// <summary>Xác phình nổ lên hàng trước của người chơi. Né và chặn không có tác dụng.</summary>
        void Burst(Fighter dead)
        {
            var row = FrontRowOf(Side.Player);
            if (dead.Enemy.DeathBlast == 0 || row.Count == 0) return;
            group++;
            Emit(BattleEventType.Burst, dead, null, 0);
            foreach (var target in row) Damage(dead, target, dead.Enemy.DeathBlast);
            RemoveDead(row);
        }

        /// <summary>Hàng trước còn ai thì là hàng trước, hết thì là những con còn lại.</summary>
        List<Fighter> FrontRowOf(Side side)
        {
            var foes = Alive(side).ToList();
            return foes.Any(f => f.InRow(true)) ? foes.Where(f => f.InRow(true)).ToList() : foes;
        }

        /// <summary>Tiến hóa chạy khi một địch chết: Chuỗi xác nổ và Đại đói.</summary>
        void RunEnemyDeathAbilities(Fighter dead)
        {
            var row = FrontRowOf(Side.Enemy);
            if (Abilities.IsEvolved(AbilityCatalog.Fuse) && row.Count > 0)
            {
                EmitAbility(AbilityCatalog.Fuse, dead);
                foreach (var target in row) Damage(dead, target, Abilities.AmountOf(AbilityCatalog.Fuse));
                RemoveDead(row);
            }
            if (Abilities.IsEvolved(AbilityCatalog.Hunger)) baits.Enqueue((dead, 1));
        }

        /// <summary>Gọi các Zombie mồi đang chờ vào ô trống đầu tiên. Hết chỗ thì thôi.</summary>
        void CallBaits()
        {
            while (baits.Count > 0)
            {
                var (source, level) = baits.Dequeue();
                int slot = Enumerable.Range(0, SlotCount).Where(s => IsFree(Side.Player, s)).DefaultIfEmpty(-1).First();
                if (slot >= 0 && Alive(Side.Player).Count() < options.MaxZombies) Add(Fighter.From(ZombieBuild.Bait(level), slot, options), source);
            }
        }

        void Add(Fighter added, Fighter caller)
        {
            added.Summoned = true;
            added.HeartReady = false;
            added.Id = fighters.Count;
            fighters.Add(added);
            SortFighters();
            group++;
            Emit(BattleEventType.Summon, caller, added, 0);
        }

        void Revive(Fighter actor, Fighter target, int hp)
        {
            group++;
            target.Hp = hp;
            Emit(BattleEventType.Revive, actor, target, hp);
        }

        void EmitAbility(AbilityDef ability, Fighter source)
        {
            group++;
            Emit(BattleEventType.Ability, null, source, 0);
            events[events.Count - 1].Ability = ability;
        }

        /// <summary>Mục tiêu do Não chọn, null nếu Não không tìm được ai.</summary>
        Fighter Aim(BrainEffect brain, Fighter actor, List<Fighter> foes)
        {
            switch (brain)
            {
                case BrainEffect.Hound: return foes.OrderBy(f => f.Hp).First();
                case BrainEffect.Butcher: return foes.OrderByDescending(f => f.Hp).First();
                case BrainEffect.Hunter: return foes.FirstOrDefault(f => !f.IsFront);
                case BrainEffect.Soldier:
                    return fighters.Where(f => f.Side == actor.Side && f != actor && f.LastVictim != null && f.LastVictim.Alive && f.LastVictim.Side != actor.Side)
                        .OrderByDescending(f => f.LastStrikeOrder).FirstOrDefault()?.LastVictim;
                default: return lastAttacker != null && lastAttacker.Alive ? lastAttacker : null;
            }
        }

        /// <param name="marked">Nhận những con do Não lính chọn, để cộng thêm 1 sát thương.</param>
        List<Fighter> PickTargets(Fighter actor, Strike strike, bool randomTarget, HashSet<Fighter> marked)
        {
            if (strike.IsHeal)
            {
                var hurt = Alive(actor.Side).Where(f => f != actor && !f.CannotHeal && f.Hp < f.MaxHp).ToList();
                if (hurt.Count == 0) return hurt;
                return new List<Fighter> { randomTarget ? hurt[random.Next(hurt.Count)] : hurt.OrderBy(f => f.Hp).First() };
            }

            var foes = Alive(actor.Side == Side.Player ? Side.Enemy : Side.Player).ToList();
            if (foes.Count == 0) return foes;

            // Đòn trúng cả hàng thì trúng hàng của con bị nhắm.
            IEnumerable<Fighter> Reach(Fighter aim) =>
                strike.Target == StrikeTarget.FrontRow ? foes.Where(f => f.InRow(aim.IsFront)) : new[] { aim };

            if (randomTarget) return Reach(foes[random.Next(foes.Count)]).ToList();
            var aimed = new List<Fighter>();
            foreach (var brain in actor.Brains)
            {
                var aim = Aim(brain, actor, foes);
                if (aim == null) continue;
                if (brain == BrainEffect.Soldier) marked.Add(aim);
                aimed.AddRange(Reach(aim));
            }
            if (aimed.Count > 0) return aimed.Distinct().ToList();

            if (strike.Target == StrikeTarget.Healthiest) return foes.OrderByDescending(f => f.Hp).Take(1).ToList();
            if (strike.Target == StrikeTarget.Weakest) return foes.OrderBy(f => f.Hp).Take(1).ToList();
            if (strike.Target == StrikeTarget.MostGenes) return foes.OrderByDescending(f => f.GeneCount).Take(1).ToList();
            // Hàng định đánh đã trống thì chuyển sang hàng còn lại.
            var row = foes.Where(f => f.InRow(strike.Target != StrikeTarget.BackOne && strike.Target != StrikeTarget.BackRow)).ToList();
            if (row.Count == 0) row = foes;
            return strike.Target == StrikeTarget.FrontRow || strike.Target == StrikeTarget.BackRow ? row : row.Take(1).ToList();
        }

        void EndRound()
        {
            if (IsOver) return;

            group++;
            foreach (var fighter in fighters.Where(f => f.Alive && f.Regen > 0 && f.Hp < f.MaxHp)) Heal(fighter, fighter, fighter.Regen);
            ResolvePending();
            if (IsOver) return;

            int LossOf(Fighter f) => f.Bleed + (f.Enemy?.BleedPerRound ?? 0) + (f.Parasite ? 1 : 0);
            DrainAll(fighters.Where(f => f.Alive && LossOf(f) > 0).ToList(), LossOf);
            if (IsOver) return;

            foreach (var fighter in Alive(Side.Enemy).ToList())
            {
                if (IsOver) return;
                if (fighter.Alive) ActAtRoundEnd(fighter);
            }

            if (!IsOver && round >= FatigueStartRound) DrainAll(fighters.Where(f => f.Alive).ToList(), round - FatigueStartRound + 1);
        }

        void DrainAll(List<Fighter> targets, int amount) => DrainAll(targets, _ => amount);

        void DrainAll(List<Fighter> targets, Func<Fighter, int> amountOf)
        {
            group++;
            foreach (var target in targets) Drain(target, amountOf(target));
            RemoveDead(targets);
            ResolvePending();
        }

        void ActAtRoundEnd(Fighter fighter)
        {
            var enemy = fighter.Enemy;
            if (enemy.Summons != null && (enemy.SummonOnce ? round == enemy.SummonEvery : round % enemy.SummonEvery == 0)) Summon(fighter);
            if (round % ScientistEvery != 0) return;
            if (enemy.IsStitcher && round <= LastRestitchRound) Restitch(fighter);
            if (enemy.Tool != ScientistTool.None) UseTool(fighter);
        }

        void UseTool(Fighter scientist)
        {
            group++;
            Emit(BattleEventType.Tool, scientist, null, 0);
            var zombies = Alive(Side.Player).ToList();
            switch (scientist.Enemy.Tool)
            {
                case ScientistTool.Gas:
                    DrainAll(zombies, 1);
                    break;
                case ScientistTool.Scalpel:
                    var victim = zombies.OrderByDescending(z => z.Hp).First();
                    foreach (var slot in victim.WearableSlots) WearPart(scientist, victim, slot, 1);
                    break;
                default:
                    var withHeads = zombies.Where(z => !z.HeadLost).ToList();
                    if (withHeads.Count == 0) break;
                    var patient = withHeads[random.Next(withHeads.Count)];
                    DisablePart(scientist, patient, patient.SlotToBreak(PartKind.Head).Value);
                    break;
            }
        }

        void Restitch(Fighter scientist)
        {
            var minion = fighters.FirstOrDefault(f => !f.Alive && f.Enemy != null && f.Enemy.IsMinion && !f.Restitched);
            if (minion == null) return;
            minion.Restitched = true;
            Revive(scientist, minion, Math.Max(1, minion.MaxHp / 2));
        }

        /// <summary>Gọi thêm một địch vào ô trống đầu tiên. Hết chỗ thì thôi. Chỗ của đệ đã gục được để dành.</summary>
        void Summon(Fighter caller)
        {
            int slot = 0;
            while (slot < SlotCount && !IsFree(caller.Side, slot)) slot++;
            if (slot == SlotCount) return;
            var kind = caller.Enemy.Summons.Length == 1 ? caller.Enemy.Summons[0] : caller.Enemy.Summons[random.Next(caller.Enemy.Summons.Length)];
            Add(Fighter.From(kind, slot, kind.MaxHpWith(options.EnemyBonusHp)), caller);
        }

        void Emit(BattleEventType type, Fighter actor, Fighter target, int amount, Trigger trigger = Trigger.OnTurn)
        {
            events.Add(new BattleEvent
            {
                Type = type, Actor = actor, Target = target, Amount = amount, Trigger = trigger,
                HpAfter = target?.Hp ?? 0, MaxHpAfter = target?.MaxHp ?? 0, Round = round, Group = group
            });
        }
    }
}
