using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Data;

namespace DesiDrift.Characters
{
    /// <summary>
    /// Module 5: passive abilities. The race-facing contracts (INitroTank,
    /// IRaceContext) are defined here so this module compiles standalone;
    /// Modules 2/3 implement them on the real car and race manager and the
    /// adapters are swapped in without changing any ability code.
    /// </summary>
    public interface INitroTank
    {
        float CurrentNitro { get; }
        float MaxNitro { get; }
        void AddNitro(float amount);
        void SetNitroLocked(bool locked);
    }

    public interface IRaceContext
    {
        bool IsRacing { get; }
        float RaceTimeSeconds { get; }
        float PlayerSpeedKmh { get; }
        Transform PlayerTransform { get; }
        IReadOnlyList<Transform> RivalTransforms { get; }
        void AddScore(int points, string reason);
        void ApplySpeedBoost(float multiplier, float durationSeconds);
        void ApplySlowMotion(float timeScale, float durationSeconds);
        void JamRivalNitro(Transform rival, float durationSeconds);
        void SetRacingLineVisible(bool visible);
        void SetSteeringAssist(float strength);
    }

    public enum AbilityTrigger { RaceStart, OnLowNitro, OnCrash, OnTakedown, OnDemand, PassiveAlways }

    public abstract class CharacterAbility
    {
        public abstract string AbilityId { get; }
        public abstract string DisplayName { get; }
        public abstract AbilityTrigger Trigger { get; }
        public abstract float CooldownSeconds { get; }
        public float RemainingCooldown { get; protected set; }
        public bool IsReady => RemainingCooldown <= 0f;
        public bool IsPassive => Trigger == AbilityTrigger.PassiveAlways;

        public virtual void Tick(float deltaTime)
        {
            if (RemainingCooldown > 0f) RemainingCooldown = Mathf.Max(0f, RemainingCooldown - deltaTime);
        }

        public virtual void OnRaceStart(IRaceContext context, INitroTank nitro) { }
        public virtual void OnLowNitro(IRaceContext context, INitroTank nitro) { }
        public virtual bool OnCrash(IRaceContext context, INitroTank nitro) => false;
        public virtual void OnTakedown(IRaceContext context, INitroTank nitro) { }
        public virtual void OnDemand(IRaceContext context, INitroTank nitro) { }
        public virtual float TakedownDamageMultiplier => 1f;
        public virtual float TakedownScoreMultiplier => 1f;
        public virtual float ComboScoreMultiplier => 1f;

        protected bool StartCooldown()
        {
            if (!IsReady) return false;
            RemainingCooldown = CooldownSeconds;
            return true;
        }
    }

    public sealed class ChaiBreakAbility : CharacterAbility
    {
        public override string AbilityId => "chai_break";
        public override string DisplayName => "Chai Break";
        public override AbilityTrigger Trigger => AbilityTrigger.OnLowNitro;
        public override float CooldownSeconds => 15f;
        public override void OnLowNitro(IRaceContext context, INitroTank nitro)
        {
            if (nitro == null || !StartCooldown()) return;
            nitro.AddNitro(25f);
            Debug.Log("[Ability] Chai Break: +25 nitro.");
        }
    }

    public sealed class RacingLineAbility : CharacterAbility
    {
        public override string AbilityId => "racing_line";
        public override string DisplayName => "Racing-Line Assist";
        public override AbilityTrigger Trigger => AbilityTrigger.RaceStart;
        public override float CooldownSeconds => 0f;
        public override void OnRaceStart(IRaceContext context, INitroTank nitro)
        {
            context?.SetRacingLineVisible(true);
            context?.SetSteeringAssist(0.6f);
        }
    }

    public sealed class CrashShieldAbility : CharacterAbility
    {
        public override string AbilityId => "crash_shield";
        public override string DisplayName => "Crash Shield";
        public override AbilityTrigger Trigger => AbilityTrigger.OnCrash;
        public override float CooldownSeconds => 0f;
        private bool _usedThisRace;
        public override void OnRaceStart(IRaceContext context, INitroTank nitro) => _usedThisRace = false;
        public override bool OnCrash(IRaceContext context, INitroTank nitro)
        {
            if (_usedThisRace) return false;
            _usedThisRace = true;
            Debug.Log("[Ability] Crash Shield absorbed the crash.");
            return true;
        }
    }

    public sealed class SlowMoDodgeAbility : CharacterAbility
    {
        public override string AbilityId => "slowmo_dodge";
        public override string DisplayName => "Slow-Mo Dodge";
        public override AbilityTrigger Trigger => AbilityTrigger.OnDemand;
        public override float CooldownSeconds => 20f;
        public override void OnDemand(IRaceContext context, INitroTank nitro)
        {
            if (context == null || !StartCooldown()) return;
            context.ApplySlowMotion(0.35f, 1.2f);
        }
    }

    public sealed class StrongTakedownAbility : CharacterAbility
    {
        public override string AbilityId => "strong_takedown";
        public override string DisplayName => "Strong Takedowns";
        public override AbilityTrigger Trigger => AbilityTrigger.PassiveAlways;
        public override float CooldownSeconds => 0f;
        public override float TakedownDamageMultiplier => 1.5f;
        public override float TakedownScoreMultiplier => 1.5f;
    }

    public sealed class NitroJamAbility : CharacterAbility
    {
        public override string AbilityId => "nitro_jam";
        public override string DisplayName => "Nitro Jam";
        public override AbilityTrigger Trigger => AbilityTrigger.OnDemand;
        public override float CooldownSeconds => 25f;
        public override void OnDemand(IRaceContext context, INitroTank nitro)
        {
            if (context == null || !StartCooldown()) return;
            Transform nearest = null;
            float nearestDistance = float.MaxValue;
            if (context.PlayerTransform != null && context.RivalTransforms != null)
            {
                foreach (var rival in context.RivalTransforms)
                {
                    if (rival == null) continue;
                    float distance = Vector3.Distance(context.PlayerTransform.position, rival.position);
                    if (distance < nearestDistance) { nearestDistance = distance; nearest = rival; }
                }
            }
            if (nearest != null) context.JamRivalNitro(nearest, 4f);
        }
    }

    public sealed class ComboMultiplierAbility : CharacterAbility
    {
        public override string AbilityId => "combo_multiplier";
        public override string DisplayName => "Combo Multiplier";
        public override AbilityTrigger Trigger => AbilityTrigger.PassiveAlways;
        public override float CooldownSeconds => 0f;
        public override float ComboScoreMultiplier => 2f;
    }

    public sealed class LaunchBoostAbility : CharacterAbility
    {
        public override string AbilityId => "launch_boost";
        public override string DisplayName => "Launch Boost";
        public override AbilityTrigger Trigger => AbilityTrigger.RaceStart;
        public override float CooldownSeconds => 0f;
        public override void OnRaceStart(IRaceContext context, INitroTank nitro)
        {
            context?.ApplySpeedBoost(1.25f, 3f);
        }
    }

    public static class CharacterAbilityFactory
    {
        public static CharacterAbility Create(string abilityId)
        {
            switch (abilityId)
            {
                case "chai_break": return new ChaiBreakAbility();
                case "racing_line": return new RacingLineAbility();
                case "crash_shield": return new CrashShieldAbility();
                case "slowmo_dodge": return new SlowMoDodgeAbility();
                case "strong_takedown": return new StrongTakedownAbility();
                case "nitro_jam": return new NitroJamAbility();
                case "combo_multiplier": return new ComboMultiplierAbility();
                case "launch_boost": return new LaunchBoostAbility();
                default: throw new ArgumentException($"Unknown ability id: {abilityId}", nameof(abilityId));
            }
        }

        public static bool TryCreate(string abilityId, out CharacterAbility ability)
        {
            try { ability = Create(abilityId); return true; }
            catch (ArgumentException) { ability = null; return false; }
        }
    }

    /// <summary>
    /// Runtime owner: equip a character, forward race events, tick cooldowns.
    /// Attach to the player car / race manager in the Race scene.
    /// </summary>
    public class CharacterAbilitySystem : MonoBehaviour
    {
        [SerializeField] private CharacterDatabase characterDatabase;

        private CharacterData _equipped;
        private CharacterAbility _ability;
        private IRaceContext _raceContext;
        private INitroTank _nitroTank;
        private bool _lowNitroFiredThisDip;

        public CharacterData EquippedCharacter => _equipped;
        public CharacterAbility Ability => _ability;
        public float TakedownDamageMultiplier => _ability != null ? _ability.TakedownDamageMultiplier : 1f;
        public float TakedownScoreMultiplier => _ability != null ? _ability.TakedownScoreMultiplier : 1f;
        public float ComboScoreMultiplier => _ability != null ? _ability.ComboScoreMultiplier : 1f;

        public event Action<string> OnAbilityTriggered;

        private void Awake()
        {
            if (characterDatabase == null) characterDatabase = ScriptableObject.CreateInstance<CharacterDatabase>();
        }

        public void BindRace(IRaceContext context, INitroTank nitro)
        {
            _raceContext = context;
            _nitroTank = nitro;
        }

        public bool EquipCharacter(string characterId)
        {
            var character = characterDatabase.GetById(characterId);
            if (character == null) return false;
            _equipped = character;
            _ability = CharacterAbilityFactory.Create(character.passiveAbilityId);
            if (ServiceLocator.TryGet<Services.ISaveService>(out var save))
            {
                save.Data.selectedCharacterId = characterId;
                _ = save.SaveAsync();
            }
            return true;
        }

        public void EquipSelectedCharacter()
        {
            string id = "chai_chacha";
            if (ServiceLocator.TryGet<Services.ISaveService>(out var save)) id = save.Data.selectedCharacterId;
            EquipCharacter(id);
        }

        private void Update()
        {
            if (_ability == null) return;
            _ability.Tick(Time.deltaTime);
            if (_nitroTank != null && _raceContext != null && _raceContext.IsRacing)
            {
                bool low = _nitroTank.CurrentNitro < _nitroTank.MaxNitro * 0.25f;
                if (low && !_lowNitroFiredThisDip)
                {
                    _lowNitroFiredThisDip = true;
                    _ability.OnLowNitro(_raceContext, _nitroTank);
                    if (_ability.AbilityId == "chai_break") OnAbilityTriggered?.Invoke("chai_break");
                }
                else if (!low) _lowNitroFiredThisDip = false;
            }
        }

        public void NotifyRaceStart()
        {
            if (_ability == null) return;
            _ability.OnRaceStart(_raceContext, _nitroTank);
            OnAbilityTriggered?.Invoke(_ability.AbilityId);
        }

        public void NotifyTakedown()
        {
            _ability?.OnTakedown(_raceContext, _nitroTank);
        }

        /// <summary>Returns true when the crash was absorbed by a shield.</summary>
        public bool NotifyCrash()
        {
            return _ability != null && _ability.OnCrash(_raceContext, _nitroTank);
        }

        public void TriggerOnDemandAbility()
        {
            if (_ability == null || _ability.Trigger != AbilityTrigger.OnDemand) return;
            if (!_ability.IsReady) { Debug.Log($"[Ability] {_ability.DisplayName} on cooldown: {_ability.RemainingCooldown:F1}s left."); return; }
            _ability.OnDemand(_raceContext, _nitroTank);
            OnAbilityTriggered?.Invoke(_ability.AbilityId);
        }

        public int ApplyComboMultiplier(int baseScore)
        {
            return Mathf.RoundToInt(baseScore * ComboScoreMultiplier);
        }

        public int ApplyTakedownScore(int baseScore)
        {
            return Mathf.RoundToInt(baseScore * TakedownScoreMultiplier);
        }
    }
}
