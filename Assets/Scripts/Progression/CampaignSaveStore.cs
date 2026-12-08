using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace LtAhmed.Progression
{
    public interface ICampaignSaveStore
    {
        CampaignSaveData Load();
        void Save(CampaignSaveData data);
        void BackupLegacy(string json);
    }

    // Same-directory atomic replacement. A fully flushed pending file is a recoverable
    // transaction after process termination; malformed files never become a new profile.
    public sealed class CampaignSaveStore : ICampaignSaveStore
    {
        [Serializable] sealed class Envelope { public string payload, checksum; }
        readonly string path, scope;
        public CampaignSaveStore(string directory, string profileScope)
        {
            scope = profileScope;
            path = Path.Combine(directory, Hash(scope) + ".json");
        }
        public static string Hash(string value)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant();
        }
        public static CampaignSaveData Clone(CampaignSaveData data) => JsonUtility.FromJson<CampaignSaveData>(JsonUtility.ToJson(data));
        public CampaignSaveData Load()
        {
            CampaignSaveData best = null; bool found = false;
            foreach (string file in new[] { path, path + ".pending", path + ".bak" })
            {
                if (!File.Exists(file)) continue;
                found = true;
                try
                {
                    var envelope = JsonUtility.FromJson<Envelope>(File.ReadAllText(file));
                    if (envelope == null || envelope.payload == null || Hash(envelope.payload) != envelope.checksum) continue;
                    var data = JsonUtility.FromJson<CampaignSaveData>(envelope.payload);
                    if (data != null && data.schemaVersion != 1)
                        throw new NotSupportedException("Campaign save uses an unsupported schema. Original files have been retained.");
                    Validate(data, scope);
                    if (best == null || data.revision > best.revision) best = data;
                }
                catch (IOException) { throw; }
                catch (UnauthorizedAccessException) { throw; }
                catch (ArgumentException) { }
                catch (InvalidDataException) { }
            }
            if (found && best == null) throw new InvalidDataException("Campaign save needs recovery. Original files have been retained.");
            return best;
        }
        public static void Validate(CampaignSaveData data, string scope)
        {
            if (data == null || data.schemaVersion != 1 || data.profileScope != scope || data.revision < 0 ||
                data.missions == null || data.receipts == null ||
                data.missions.Any(m => m == null || string.IsNullOrEmpty(m.missionId) || m.completionCount < 0 ||
                    (m.completed && (!m.unlocked || m.completionCount == 0))) ||
                data.missions.Select(m => m.missionId).Distinct().Count() != data.missions.Count ||
                data.receipts.Any(r => r == null || string.IsNullOrEmpty(r.attemptId) || string.IsNullOrEmpty(r.missionId)) ||
                data.receipts.Select(r => r.attemptId).Distinct().Count() != data.receipts.Count)
                throw new InvalidDataException("Unsupported or invalid campaign save.");
            // Additive v1 fields: older profiles have no XP outbox and earn no retroactive rewards.
            if (data.xpReceipts == null) data.xpReceipts = new System.Collections.Generic.List<MissionXPReceipt>();
            var eligible = data.receipts.Where(r => r.xpPolicyVersion == 1).ToList();
            var eligibleByAttempt = eligible.ToDictionary(r => r.attemptId);
            if (data.xpSequence < 0 || data.xpSequence > 9007199254740991L ||
                (data.xpSequence > 0 && !Guid.TryParseExact(data.xpStreamId, "N", out _)) ||
                eligible.Any(r => string.IsNullOrEmpty(r.xpPlayerId) ||
                    !Guid.TryParseExact(r.xpStreamId, "N", out _) || r.xpSequence <= 0 || r.xpSequence > 9007199254740991L ||
                    (r.xpStreamId == data.xpStreamId && r.xpSequence > data.xpSequence)) ||
                eligible.Select(r => r.xpStreamId + ":" + r.xpSequence).Distinct().Count() != eligible.Count ||
                data.xpReceipts.Any(r => r == null || !eligibleByAttempt.TryGetValue(r.attemptId, out var e) ||
                    e.xpPlayerId != r.playerId || e.xpStreamId != r.streamId || e.xpSequence != r.sequence || e.missionId != r.missionId ||
                    (r.confirmed ? r.xpAwarded <= 0 : r.xpAwarded != -1)) ||
                data.xpReceipts.Select(r => r.attemptId).Distinct().Count() != data.xpReceipts.Count)
                throw new InvalidDataException("Invalid campaign XP outbox. Progress was not reset.");
        }
        public void Save(CampaignSaveData data)
        {
            Validate(data, scope);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string payload = JsonUtility.ToJson(data);
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Envelope { payload = payload, checksum = Hash(payload) }));
            using (var file = new FileStream(path + ".pending", FileMode.Create, FileAccess.Write, FileShare.None))
            { file.Write(bytes, 0, bytes.Length); file.Flush(true); }
            if (File.Exists(path)) File.Replace(path + ".pending", path, path + ".bak");
            else File.Move(path + ".pending", path);
        }
        public void BackupLegacy(string json)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string backup = path + ".legacy.json";
            if (File.Exists(backup)) return;
            using (var file = new FileStream(backup, FileMode.CreateNew, FileAccess.Write))
            {
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                file.Write(bytes, 0, bytes.Length); file.Flush(true);
            }
        }
    }
}
