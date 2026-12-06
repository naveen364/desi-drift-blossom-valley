using UnityEngine;

namespace DesiDrift.Data
{
    [CreateAssetMenu(fileName = "NewCharacter", menuName = "Desi Drift/Character Data")]
    public class CharacterData : ScriptableObject
    {
        public string characterId;
        public string displayName;
        public string catchphrase;
        public string passiveAbilityId;
        [TextArea] public string passiveDescription;
        [TextArea] public string bio;
        public GameObject characterPrefab;
        public Sprite icon;
        public Sprite portrait;
        public AudioClip voiceLine;
        public int unlockCostCoins;
        public int shardCost = 20;
        public bool isSecretUnlock;
    }
}
