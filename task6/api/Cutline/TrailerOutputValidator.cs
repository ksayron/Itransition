using System.Security.Cryptography;
using System.Text.Json;

internal static class TrailerOutputValidator
{
    private const string Profile = "v3-held-rag-preview-v1";
    private const string RightsHold = "underlying-rights-not-independently-verified";

    public static bool Matches(string video, string planPath, string reportPath,
        DirectorBrief brief, string revision)
    {
        try
        {
            if (!ValidVideo(video) || !ValidJson(planPath) || !ValidJson(reportPath))
                return false;

            using var planDocument = JsonDocument.Parse(File.ReadAllBytes(planPath));
            using var reportDocument = JsonDocument.Parse(File.ReadAllBytes(reportPath));
            var plan = planDocument.RootElement;
            var report = reportDocument.RootElement;

            if (!MatchesFilm(plan, brief, "schema") || !MatchesFilm(report, brief, "mode"))
                return false;

            if (report.GetProperty("cutline_revision").GetString() != revision ||
                report.GetProperty("plan_file_sha256").GetString() != FileHash(planPath) ||
                report.GetProperty("mp4_sha256").GetString() != FileHash(video) ||
                report.GetProperty("bytes").GetInt64() != new FileInfo(video).Length)
            {
                return false;
            }

            return ValidatePlan(plan) && ValidateReport(report) && MatchesStorybank(plan, report);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or
            JsonException or KeyNotFoundException or InvalidOperationException or FormatException or ArgumentException)
        {
            return false;
        }
    }

    private static bool MatchesFilm(JsonElement value, DirectorBrief brief, string profileField)
    {
        bool correctIdentity =
            value.GetProperty(profileField).GetString() == Profile &&
            value.GetProperty("movieId").GetString() == brief.MovieId &&
            value.GetProperty("title").GetString() == brief.Title &&
            value.GetProperty("locale").GetString() == brief.Locale &&
            value.GetProperty("genre").GetString() == brief.Genre &&
            value.GetProperty("seed").GetString() == brief.Seed;

        if (!correctIdentity)
            return false;

        bool correctStorybank =
            value.GetProperty("offline_storybank").GetBoolean() &&
            value.GetProperty("storybank_family_id").GetString() == brief.FamilyId &&
            value.GetProperty("storybank_fallback").ValueKind == JsonValueKind.Null &&
            value.GetProperty("story_visual_grammar").GetString() == "family-cinematic-beats-v1" &&
            value.GetProperty("render_grade").GetString() == "source-color" &&
            value.GetProperty("storybank_review").GetString() is "visual-contact-sheet" or "metadata-only";

        return correctStorybank &&
            value.GetProperty("frames").GetInt32() == 360 &&
            value.GetProperty("fps").GetInt32() == 24;
    }

    private static bool MatchesStorybank(JsonElement plan, JsonElement report)
    {
        string? bankHash = report.GetProperty("storybank_sha256").GetString();

        return plan.GetProperty("pins").GetProperty("storybank_sha256").GetString() == bankHash &&
            plan.GetProperty("storybank_variant").GetInt32() == report.GetProperty("storybank_variant").GetInt32() &&
            IsSha256(bankHash);
    }

    private static bool ValidatePlan(JsonElement plan)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        int cursor = 0;

        foreach (var shot in plan.GetProperty("shots").EnumerateArray())
        {
            string? id = shot.GetProperty("id").GetString();
            string? hash = shot.GetProperty("sha256").GetString();
            int length = shot.GetProperty("length").GetInt32();
            int trim = shot.GetProperty("trim").GetInt32();

            if (!IsSha256(hash) || id != "cinema-" + hash || !ids.Add(id!))
                return false;

            if (shot.GetProperty("selection_mode").GetString() != "offline-storybank" ||
                shot.GetProperty("state").GetString() != "editorial-and-rights-hold" ||
                !IsHeld(shot))
            {
                return false;
            }

            if (shot.GetProperty("at").GetInt32() != cursor || trim < 0 ||
                length <= 0 || length > 360 - cursor)
            {
                return false;
            }

            cursor += length;
        }

        return ids.Count == 5 &&
            cursor == plan.GetProperty("card").GetInt32() &&
            plan.GetProperty("montage").GetProperty("title_frames").GetInt32() == 360 - cursor;
    }

    private static bool ValidateReport(JsonElement report)
    {
        int contextual = report.GetProperty("contextual_cutaway_shots").GetInt32();
        int world = report.GetProperty("family_world_hint_shots").GetInt32();
        int neutral = report.GetProperty("neutral_cutaway_shots").GetInt32();

        if (!report.GetProperty("held_staging_only").GetBoolean() ||
            !IsHeld(report) ||
            !report.GetProperty("no_full_rag").GetBoolean() ||
            !report.GetProperty("no_vlm").GetBoolean())
        {
            return false;
        }

        bool correctShots = report.GetProperty("selected_visuals").GetInt32() == 5 &&
            world >= 0 && contextual >= 0 && neutral >= 0 &&
            neutral <= contextual && world + contextual == 5;

        if (!correctShots)
            return false;

        bool correctVideo =
            report.GetProperty("width").GetInt32() == 1280 &&
            report.GetProperty("height").GetInt32() == 720 &&
            report.GetProperty("codec").GetString() == "h264" &&
            Duration15(report, "duration_s");

        bool correctAudio =
            report.GetProperty("audio_streams").GetInt32() == 1 &&
            report.GetProperty("audio_codec").GetString() == "aac" &&
            report.GetProperty("audio_channels").GetInt32() == 2;

        return correctVideo && correctAudio &&
            IsSha256(report.GetProperty("decoded_rgb_sha256").GetString()) &&
            IsSha256(report.GetProperty("plan_sha256").GetString()) &&
            ValidateAudio(report.GetProperty("audio_report"));
    }

    private static bool IsHeld(JsonElement value)
    {
        return !value.GetProperty("active_pool").GetBoolean() &&
            !value.GetProperty("safe_pool_eligible").GetBoolean() &&
            value.GetProperty("rights_status").GetString() == RightsHold;
    }

    private static bool ValidateAudio(JsonElement audio)
    {
        bool originalScore =
            audio.GetProperty("audio_version").GetString() == "procedural-trailer-score-3" &&
            !audio.GetProperty("audio_uses_source_footage").GetBoolean() &&
            audio.GetProperty("audio_variant").GetInt32() is >= 0 and <= 2 &&
            !string.IsNullOrWhiteSpace(audio.GetProperty("audio_profile").GetString());

        if (!originalScore)
            return false;

        bool correctAudioFormat =
            audio.GetProperty("audio_sample_rate").GetInt32() == 48000 &&
            audio.GetProperty("audio_channels").GetInt32() == 2 &&
            audio.GetProperty("audio_samples").GetInt32() == 720000 &&
            audio.GetProperty("audio_codec").GetString() == "aac" &&
            Duration15(audio, "audio_duration_s") &&
            Duration15(audio, "audio_mux_duration_s") &&
            IsSha256(audio.GetProperty("audio_pcm_sha256").GetString());

        if (!correctAudioFormat)
            return false;

        string? source = audio.GetProperty("audio_source").GetString();
        string? cue = audio.GetProperty("audio_cue").GetString();
        string? hash = audio.GetProperty("audio_cue_sha256").GetString();

        if (cue is null)
            return source == "original seeded oscillators and noise only" && hash is null;

        return source == "local original Sound-generated cue + original seeded synthesis" && IsSha256(hash);
    }

    private static bool Duration15(JsonElement value, string name)
    {
        return Math.Abs(value.GetProperty(name).GetDouble() - 15.0) <= 0.05;
    }

    private static bool ValidJson(string file)
    {
        return File.Exists(file) && new FileInfo(file).Length is > 0 and <= CutlineClient.MaxJsonBytes;
    }

    private static bool ValidVideo(string file)
    {
        if (!File.Exists(file) || new FileInfo(file).Length is <= 1024 or > CutlineClient.MaxVideoBytes)
            return false;

        using var stream = File.OpenRead(file);
        Span<byte> header = stackalloc byte[8];

        return stream.Read(header) == header.Length && header[4..8].SequenceEqual("ftyp"u8);
    }

    public static bool IsSha256(string? value)
    {
        return value?.Length == 64 && value.All(character =>
            character is >= '0' and <= '9' or >= 'a' and <= 'f');
    }

    private static string FileHash(string path)
    {
        using var file = File.OpenRead(path);

        return Convert.ToHexStringLower(SHA256.HashData(file));
    }
}

