using System;
using System.Collections.Generic;
using MUPrototype.Battle.Core;
using UnityEngine;

namespace MUPrototype.Battle.Presentation
{
    public sealed class BattleHUDController : MonoBehaviour
    {
        [SerializeField] BattleHUDView view;
        public event Action<string, int> OnActiveSkillClicked;
        public event Action<string> OnCharacterCardClicked;
        public event Action<ReactionType> OnReactionSelected;
        public event Action OnSupportClicked;
        public event Action<bool> OnAutoBattleChanged;
        public event Action<string> OnPassiveTooltipRequested;
        public event Action<string> OnReactionPointClicked;
        void Awake()
        {
            if (!view) view = GetComponent<BattleHUDView>();
            if (!view) return;
            view.ActiveSkillClicked += (id, index) => OnActiveSkillClicked?.Invoke(id, index);
            view.CharacterCardClicked += id => OnCharacterCardClicked?.Invoke(id);
            view.ReactionSelected += type => OnReactionSelected?.Invoke(type);
            view.SupportClicked += () => OnSupportClicked?.Invoke();
            view.AutoBattleChanged += value => OnAutoBattleChanged?.Invoke(value);
            view.PassiveTooltipRequested += id => OnPassiveTooltipRequested?.Invoke(id);
            view.ReactionPointClicked += id => OnReactionPointClicked?.Invoke(id);
        }
        public void SetBattleUIState(BattleUIState state) => view.SetBattleUIState(state);
        public void SetCurrentTurnActor(string actorId) => view.SetCurrentTurnActor(actorId);
        public void SetPartyCharacters(IReadOnlyList<CharacterBattleUIData> characters) => view.SetPartyCharacters(characters);
        public void UpdateCharacterHP(string id, float current, float max) => view.UpdateCharacterHP(id, current, max);
        public void SetCharacterSelected(string id, bool selected) => view.SetCharacterSelected(id, selected);
        public void SetActiveSkill(string id, int index, SkillBattleUIData data) => view.SetActiveSkill(id, index, data);
        public void SetSkillCooldown(string id, int index, int remaining, int max) => view.SetSkillCooldown(id, index, remaining, max);
        public void SetPassiveSkill(string id, PassiveBattleUIData data) => view.SetPassiveSkill(id, data);
        public void ShowReactionWindow(ReactionPromptUIData data) => view.ShowReactionWindow(data);
        public void SetReactionTimer(float normalized, float seconds) => view.SetReactionTimer(normalized, seconds);
        public void SetSelectedReaction(ReactionType type) => view.SetSelectedReaction(type);
        public void HideReactionWindow() => view.HideReactionWindow();
        public void SetSupportData(SupportBattleUIData data) => view.SetSupportData(data);
        public void SetSupportAvailable(bool value) => view.SetSupportAvailable(value);
        public void SetAutoBattle(bool value) => view.SetAutoBattle(value);
        public void SetChaosGauge(float value) => view.SetChaosGauge(value);
        public void SetGuideMessage(string message) => view.SetGuideMessage(message);
    }
}
