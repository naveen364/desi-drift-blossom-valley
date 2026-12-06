using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace DesiDrift.Social
{
    [Serializable]
    public class FriendData
    {
        public string playerId;
        public string playerName;
        public string inviteCode;
        public int level;
        public int rankedPoints;
        public bool isOnline;
        public string lastSeenUtc;
    }

    [Serializable]
    public class FriendRequest
    {
        public string fromPlayerId;
        public string fromPlayerName;
        public string utcTime;
    }

    [Serializable]
    public class FriendSaveData
    {
        public int version = 1;
        public string myPlayerId = "";
        public string myInviteCode = "";
        public string myPlayerName = "You";
        public List<FriendData> friends = new List<FriendData>();
        public List<FriendRequest> incomingRequests = new List<FriendRequest>();
        public List<FriendRequest> outgoingRequests = new List<FriendRequest>();
    }

    /// <summary>
    /// Module 11 - friends. Every player has a permanent invite code
    /// (e.g. DESI-4821). Add a friend by code, accept / decline requests,
    /// remove friends. No server is needed: requests are stored locally and
    /// the same interface can be backed by a cloud service later.
    /// Friend ids are used by LeaderboardManager for the friends-only view.
    /// </summary>
    public class FriendSystem : MonoBehaviour
    {
        private static FriendSystem _instance;
        public static FriendSystem Instance
        {
            get
            {
                if (_instance == null) _instance = FindObjectOfType<FriendSystem>();
                if (_instance == null)
                {
                    var go = new GameObject("FriendSystem");
                    _instance = go.AddComponent<FriendSystem>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        public FriendSaveData Data { get; private set; } = new FriendSaveData();
        public string MyPlayerId => Data.myPlayerId;
        public string MyInviteCode => Data.myInviteCode;

        private string SavePath => Path.Combine(Application.persistentDataPath, "friends_v1.json");
        private const int MaxFriends = 100;

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
            if (string.IsNullOrEmpty(Data.myPlayerId)) Data.myPlayerId = Guid.NewGuid().ToString("N").Substring(0, 12);
            if (string.IsNullOrEmpty(Data.myInviteCode)) Data.myInviteCode = GenerateInviteCode();
            Save();
        }

        public void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    var loaded = JsonUtility.FromJson<FriendSaveData>(File.ReadAllText(SavePath));
                    if (loaded != null) Data = loaded;
                }
            }
            catch (Exception e) { Debug.LogWarning($"[Friends] Load failed: {e.Message}"); }
        }

        public void Save()
        {
            try { File.WriteAllText(SavePath, JsonUtility.ToJson(Data, true)); }
            catch (Exception e) { Debug.LogWarning($"[Friends] Save failed: {e.Message}"); }
        }

        public static string GenerateInviteCode()
        {
            return "DESI-" + UnityEngine.Random.Range(1000, 9999);
        }

        public bool IsFriend(string playerId) => Data.friends.Any(f => f.playerId == playerId);

        public List<string> GetFriendIds() => Data.friends.Select(f => f.playerId).ToList();
        public List<FriendData> GetFriends() => new List<FriendData>(Data.friends);

        public bool AddFriendByCode(string inviteCode, string playerId, string playerName)
        {
            if (string.IsNullOrWhiteSpace(inviteCode)) return false;
            if (inviteCode == Data.myInviteCode) return false;
            if (Data.friends.Count >= MaxFriends) return false;
            if (IsFriend(playerId)) return false;
            Data.friends.Add(new FriendData
            {
                playerId = playerId,
                playerName = playerName,
                inviteCode = inviteCode.Trim().ToUpperInvariant(),
                lastSeenUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            });
            Save();
            return true;
        }

        public bool RemoveFriend(string playerId)
        {
            int removed = Data.friends.RemoveAll(f => f.playerId == playerId);
            if (removed > 0) Save();
            return removed > 0;
        }

        public bool SendFriendRequest(string toPlayerId, string toPlayerName)
        {
            if (toPlayerId == Data.myPlayerId) return false;
            if (IsFriend(toPlayerId)) return false;
            if (Data.outgoingRequests.Any(r => r.fromPlayerId == toPlayerId)) return false;
            Data.outgoingRequests.Add(new FriendRequest { fromPlayerId = Data.myPlayerId, fromPlayerName = Data.myPlayerName, utcTime = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ") });
            Save();
            return true;
        }

        public void ReceiveFriendRequest(string fromPlayerId, string fromPlayerName)
        {
            if (fromPlayerId == Data.myPlayerId) return;
            if (IsFriend(fromPlayerId)) return;
            if (Data.incomingRequests.Any(r => r.fromPlayerId == fromPlayerId)) return;
            Data.incomingRequests.Add(new FriendRequest { fromPlayerId = fromPlayerId, fromPlayerName = fromPlayerName, utcTime = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ") });
            Save();
        }

        public bool AcceptFriendRequest(string fromPlayerId)
        {
            var req = Data.incomingRequests.FirstOrDefault(r => r.fromPlayerId == fromPlayerId);
            if (req == null) return false;
            Data.incomingRequests.Remove(req);
            if (Data.friends.Count >= MaxFriends) { Save(); return false; }
            Data.friends.Add(new FriendData
            {
                playerId = req.fromPlayerId,
                playerName = req.fromPlayerName,
                lastSeenUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            });
            Save();
            return true;
        }

        public bool DeclineFriendRequest(string fromPlayerId)
        {
            int removed = Data.incomingRequests.RemoveAll(r => r.fromPlayerId == fromPlayerId);
            if (removed > 0) Save();
            return removed > 0;
        }

        public List<FriendRequest> GetIncomingRequests() => new List<FriendRequest>(Data.incomingRequests);
        public List<FriendRequest> GetOutgoingRequests() => new List<FriendRequest>(Data.outgoingRequests);
    }
}
