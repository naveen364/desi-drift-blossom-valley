using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Economy;
using DesiDrift.Services;

namespace DesiDrift.Social
{
    [Serializable]
    public class ClubMember
    {
        public string playerId;
        public string playerName;
        public int contributionPoints;
        public bool isLeader;
        public string joinedUtc;
    }

    [Serializable]
    public class ClubGoal
    {
        public string goalId;
        public string description;
        public int target;
        public int progress;
        public int rewardCoins;
        public int rewardTokens;
        public bool claimed;
    }

    [Serializable]
    public class ClubChatMessage
    {
        public string senderId;
        public string senderName;
        public string text;
        public string utcTime;
    }

    [Serializable]
    public class ClubData
    {
        public string clubId = "";
        public string name = "";
        public string tag = "";
        public string inviteCode = "";
        public List<ClubMember> members = new List<ClubMember>();
        public List<ClubGoal> goals = new List<ClubGoal>();
        public List<ClubChatMessage> chat = new List<ClubChatMessage>();
        public string createdUtc = "";
    }

    [Serializable]
    public class ClubSaveData
    {
        public int version = 1;
        public ClubData myClub;
        public List<ClubData> discoverableClubs = new List<ClubData>();
    }

    /// <summary>
    /// Module 11 - clubs. Create / join / leave, weekly club goals, and
    /// club chat with a profanity filter. All state is local in clubs_v1.json
    /// until a backend exists; the interface is the same either way, so no
    /// caller changes when cloud clubs arrive. Max 30 members per club.
    /// </summary>
    public class ClubSystem : MonoBehaviour
    {
        private static ClubSystem _instance;
        public static ClubSystem Instance
        {
            get
            {
                if (_instance == null) _instance = FindObjectOfType<ClubSystem>();
                if (_instance == null)
                {
                    var go = new GameObject("ClubSystem");
                    _instance = go.AddComponent<ClubSystem>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        public ClubSaveData Data { get; private set; } = new ClubSaveData();
        public ClubData MyClub => Data.myClub;
        public bool IsInClub => Data.myClub != null;

        private string SavePath => Path.Combine(Application.persistentDataPath, "clubs_v1.json");
        private const int MaxChatMessages = 50;

        public static readonly string[] ProfanityList = new string[]
        {
            "abuse", "hate", "idiot", "stupid", "cheat", "scam", "spam",
            "bakwas", "bekaar", "gali", "harami", "chutiya", "madarchod", "behenchod",
            "fuck", "shit", "bitch", "bastard", "damn",
        };

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
            SeedDiscoverableClubs();
        }

        public void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    var loaded = JsonUtility.FromJson<ClubSaveData>(File.ReadAllText(SavePath));
                    if (loaded != null) Data = loaded;
                }
            }
            catch (Exception e) { Debug.LogWarning($"[Club] Load failed: {e.Message}"); }
        }

        public void Save()
        {
            try { File.WriteAllText(SavePath, JsonUtility.ToJson(Data, true)); }
            catch (Exception e) { Debug.LogWarning($"[Club] Save failed: {e.Message}"); }
        }

        private void SeedDiscoverableClubs()
        {
            if (Data.discoverableClubs.Count > 0) return;
            Data.discoverableClubs.Add(CreateClubData("Blossom Racers", "BLSM", "BLSM-1001"));
            Data.discoverableClubs.Add(CreateClubData("Chai Drifters", "CHAI", "CHAI-2002"));
            Data.discoverableClubs.Add(CreateClubData("Pahadi Speed", "PAHA", "PAHA-3003"));
            Save();
        }

        private ClubData CreateClubData(string name, string tag, string inviteCode)
        {
            return new ClubData
            {
                clubId = Guid.NewGuid().ToString("N").Substring(0, 12),
                name = name,
                tag = tag,
                inviteCode = inviteCode,
                createdUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                goals = DefaultWeeklyGoals(),
            };
        }

        public static List<ClubGoal> DefaultWeeklyGoals()
        {
            return new List<ClubGoal>
            {
                new ClubGoal { goalId = "club_races_50", description = "Win 50 races as a club", target = 50, progress = 0, rewardCoins = 5000, rewardTokens = 10 },
                new ClubGoal { goalId = "club_takedowns_100", description = "Score 100 takedowns as a club", target = 100, progress = 0, rewardCoins = 3000, rewardTokens = 5 },
                new ClubGoal { goalId = "club_petals_500", description = "Collect 500 petals as a club", target = 500, progress = 0, rewardCoins = 2000, rewardTokens = 5 },
            };
        }

        public bool CreateClub(string name, string tag, string playerId, string playerName)
        {
            if (IsInClub) return false;
            if (string.IsNullOrWhiteSpace(name) || name.Length > 24) return false;
            if (!ServiceLocator.TryGet<IEconomyService>(out var economy)) return false;
            if (!economy.SpendCoins(BalanceTables.ClubCreateCostCoins, "club_create")) return false;
            var club = CreateClubData(name.Trim(), tag.Trim().ToUpperInvariant(), GenerateInviteCode(tag));
            club.members.Add(new ClubMember { playerId = playerId, playerName = playerName, isLeader = true, joinedUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ") });
            Data.myClub = club;
            Save();
            return true;
        }

        public static string GenerateInviteCode(string tag)
        {
            string clean = string.IsNullOrEmpty(tag) ? "CLUB" : new string(tag.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
            if (clean.Length > 4) clean = clean.Substring(0, 4);
            return clean + "-" + UnityEngine.Random.Range(1000, 9999);
        }

        public bool JoinClub(string inviteCode, string playerId, string playerName)
        {
            if (IsInClub) return false;
            var club = Data.discoverableClubs.FirstOrDefault(c => c.inviteCode == inviteCode);
            if (club == null) return false;
            if (club.members.Count >= BalanceTables.MaxClubMembers) return false;
            club.members.Add(new ClubMember { playerId = playerId, playerName = playerName, joinedUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ") });
            Data.myClub = club;
            Save();
            return true;
        }

        public bool LeaveClub(string playerId)
        {
            if (!IsInClub) return false;
            Data.myClub.members.RemoveAll(m => m.playerId == playerId);
            Data.myClub = null;
            Save();
            return true;
        }

        public void AddGoalProgress(string goalId, int amount)
        {
            if (!IsInClub) return;
            foreach (var goal in Data.myClub.goals)
            {
                if (goal.goalId == goalId)
                {
                    goal.progress = Math.Min(goal.target, goal.progress + amount);
                    break;
                }
            }
            Save();
        }

        public bool ClaimGoalReward(string goalId)
        {
            if (!IsInClub) return false;
            foreach (var goal in Data.myClub.goals)
            {
                if (goal.goalId != goalId || goal.claimed || goal.progress < goal.target) continue;
                goal.claimed = true;
                Save();
                if (!ServiceLocator.TryGet<IEconomyService>(out var economy)) return false;
                if (goal.rewardCoins > 0) economy.AddCoins(goal.rewardCoins, "club_goal");
                if (goal.rewardTokens > 0) economy.AddTokens(goal.rewardTokens, "club_goal");
                return true;
            }
            return false;
        }

        public static string FilterProfanity(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string result = text;
            foreach (var word in ProfanityList)
            {
                string masked = new string('*', word.Length);
                int index = 0;
                while ((index = result.ToLowerInvariant().IndexOf(word, index, StringComparison.Ordinal)) >= 0)
                {
                    result = result.Substring(0, index) + masked + result.Substring(index + word.Length);
                    index += masked.Length;
                }
            }
            return result;
        }

        public bool SendClubMessage(string senderId, string senderName, string text)
        {
            if (!IsInClub) return false;
            if (string.IsNullOrWhiteSpace(text) || text.Length > 200) return false;
            Data.myClub.chat.Add(new ClubChatMessage
            {
                senderId = senderId,
                senderName = senderName,
                text = FilterProfanity(text.Trim()),
                utcTime = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            });
            while (Data.myClub.chat.Count > MaxChatMessages) Data.myClub.chat.RemoveAt(0);
            Save();
            return true;
        }

        public List<ClubChatMessage> GetChatHistory() => IsInClub ? new List<ClubChatMessage>(Data.myClub.chat) : new List<ClubChatMessage>();
        public List<ClubData> GetDiscoverableClubs() => new List<ClubData>(Data.discoverableClubs);
    }
}
