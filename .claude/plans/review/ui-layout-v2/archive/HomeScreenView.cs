using System;
using System.Collections.Generic;
using Game.Presentation.Pooling;
using Game.Presentation.ViewModels;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>
    /// Create Content CTA + the live feed (lower half of Home, per SPEC §6.1 — there is no
    /// separate feed screen). Room + character are owned by the shared
    /// <see cref="Room.RoomDioramaView"/> (SPEC-pixel-pivot-phase4 §2/§9) which paints behind
    /// every screen; this view no longer touches either.
    /// </summary>
    public sealed class HomeScreenView
    {
        private readonly VisualElement _root;
        private readonly Button _createButton;
        private readonly Label _ctaLabel;
        private readonly VisualElement _ctaIcon;
        private readonly Button _shopButton;
        private readonly ScrollView _feed;
        private readonly VisualElement _heartHolder;
        private readonly VisualElement _boostChip;
        private readonly Label _boostChipLabel;

        private CtaMode _ctaMode = CtaMode.Create;

        private readonly VisualTreeAsset _postCardAsset;
        private readonly ObjectPool<PostCardView> _cardPool;
        private readonly HeartBurstPool _heartPool;
        private readonly List<PostCardView> _activeCards = new List<PostCardView>();

        private HomeViewModel _vm;

        public float TickDuration { get; set; } = 0.625f;
        public event Action CreateClicked;
        public event Action ShopClicked;

        /// <summary>SPEC-energy.md §2.2/§4.1: fired instead of CreateClicked when the CTA
        /// currently reads REST (Energy &lt; CostPerPost) — the CTA never fires both.</summary>
        public event Action RestClicked;

        public HomeScreenView(VisualElement root, VisualTreeAsset postCardAsset, IReadOnlyList<Sprite> heartBurstFrames)
        {
            _root = root;
            _postCardAsset = postCardAsset;
            Util.ResponsiveAspect.Bind(_root);

            _createButton = root.Q<Button>("create-button");
            _ctaLabel = root.Q<Label>("cta-label");
            _ctaIcon = root.Q<VisualElement>("cta-icon");
            _shopButton = root.Q<Button>("shop-button");
            _feed = root.Q<ScrollView>("feed");
            _heartHolder = root.Q<VisualElement>("heart-holder");
            _boostChip = root.Q<VisualElement>("boost-chip");
            _boostChipLabel = root.Q<Label>("boost-chip-label");

            _heartPool = new HeartBurstPool(_heartHolder, heartBurstFrames);
            _cardPool = new ObjectPool<PostCardView>(CreateCard, prewarm: 6);

            _createButton.clicked += OnCtaClicked;
            _shopButton.clicked += () => ShopClicked?.Invoke();
        }

        private void OnCtaClicked()
        {
            if (_ctaMode == CtaMode.Create) CreateClicked?.Invoke();
            else RestClicked?.Invoke();
        }

        /// <summary>SPEC-energy.md §2.2: morphs the Home CTA the moment Energy &lt;
        /// CostPerPost, driven from EnergyChanged — never lets the player burn 3 taps +
        /// 2.5s and get refused at the end.</summary>
        public void SetCtaMode(CtaMode mode)
        {
            if (_ctaMode == mode) return;
            _ctaMode = mode;
            _ctaLabel.text = mode == CtaMode.Create ? "Create Content" : "REST";
            _ctaIcon.style.display = mode == CtaMode.Create ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private PostCardView CreateCard()
        {
            VisualElement instance = _postCardAsset.Instantiate();
            VisualElement cardRoot = instance.childCount > 0 ? instance[0] : instance;
            cardRoot.style.display = DisplayStyle.None;
            _feed.Add(instance);
            return new PostCardView(cardRoot, _heartPool);
        }

        public void Bind(HomeViewModel vm)
        {
            _vm = vm;
            _vm.PostAdded += OnPostAdded;
            _vm.NextPostReachBonusPercentChanged += SetBoostBadge;
            SetBoostBadge(_vm.NextPostReachBonusPercent);
        }

        /// <summary>SPEC-events.md §8.5: shown when NextPostReachBonusPercent != 0 —
        /// accent tint for a positive bonus, --color-text-secondary tint for a penalty.</summary>
        private void SetBoostBadge(int percent)
        {
            if (percent == 0)
            {
                _boostChip.style.display = DisplayStyle.None;
                return;
            }

            string sign = percent > 0 ? "+" : "";
            _boostChipLabel.text = $"NEXT POST {sign}{percent}% REACH";
            _boostChip.EnableInClassList("home-screen__boost-chip--positive", percent > 0);
            _boostChip.EnableInClassList("home-screen__boost-chip--negative", percent < 0);
            _boostChip.style.display = DisplayStyle.Flex;
        }

        private void OnPostAdded(PostCardViewModel cardVm)
        {
            if (!_cardPool.TryGet(out PostCardView card)) return;

            card.Root.style.display = DisplayStyle.Flex;
            card.Root.SendToBack();
            card.Bind(cardVm, TickDuration);
            _activeCards.Insert(0, card);
        }

        public void Tick(float deltaTime)
        {
            for (int i = 0; i < _activeCards.Count; i++) _activeCards[i].Tick(deltaTime);
            _heartPool.Tick(deltaTime);
        }

        public void SetVisible(bool visible)
        {
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

#if UNITY_EDITOR
        /// <summary>Gate-evidence hooks: current CTA mode/label and the CTA's resolved
        /// world rect, for a runtime tap-target size check. Compiled out of every
        /// non-editor build.</summary>
        public CtaMode DebugCtaMode => _ctaMode;
        public string DebugCtaLabelText => _ctaLabel?.text;
        public Rect DebugCreateButtonWorldBound => _createButton.worldBound;
        public Rect DebugFeedSheetWorldBound => _root.Q<VisualElement>("feed-sheet").worldBound;
#endif
    }
}
