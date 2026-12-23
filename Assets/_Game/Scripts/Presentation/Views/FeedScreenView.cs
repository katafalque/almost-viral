using System;
using System.Collections.Generic;
using Game.Presentation.Pooling;
using Game.Presentation.ViewModels;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>
    /// SPEC-ui-layout-v2.md §3.2: renamed from HomeScreenView — the live feed of post
    /// cards, now its own full-height tab. The Create CTA, SHOP button, and boost chip
    /// all moved to <see cref="AppShellView"/> (R4); this view is feed-only now. Room +
    /// character are owned by the shared <see cref="Room.RoomDioramaView"/>, which this
    /// view never touches.
    /// </summary>
    public sealed class FeedScreenView
    {
        private readonly VisualElement _root;
        private readonly ScrollView _feed;
        private readonly VisualElement _heartHolder;

        private readonly VisualTreeAsset _postCardAsset;
        private readonly ObjectPool<PostCardView> _cardPool;
        private readonly HeartBurstPool _heartPool;
        private readonly List<PostCardView> _activeCards = new List<PostCardView>();

        private HomeViewModel _vm;

        public float TickDuration { get; set; } = 0.625f;

        public FeedScreenView(VisualElement root, VisualTreeAsset postCardAsset, IReadOnlyList<Sprite> heartBurstFrames)
        {
            _root = root;
            _postCardAsset = postCardAsset;

            _feed = root.Q<ScrollView>("feed");
            _heartHolder = root.Q<VisualElement>("heart-holder");

            _heartPool = new HeartBurstPool(_heartHolder, heartBurstFrames);
            _cardPool = new ObjectPool<PostCardView>(CreateCard, prewarm: 6);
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
        /// <summary>Gate-evidence hook: the feed sheet's resolved world rect. Compiled
        /// out of every non-editor build.</summary>
        public Rect DebugFeedSheetWorldBound => _root.Q<VisualElement>("feed-sheet").worldBound;
#endif
    }
}
