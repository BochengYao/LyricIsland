import { authorizeContent } from "../lib/content-auth.mjs";
import { handleSongNomination, handleAdminNominations } from "../lib/song-nominations.mjs";

// This source is converted into esa-dist/entry.js during deployment.
// Build-time placeholders are injected only into the server-side function artifact.
const CONFIG = Object.freeze({
  supabaseUrl: "__ESA_SUPABASE_URL__",
  supabaseKey: "__ESA_SUPABASE_SERVICE_ROLE_KEY__",
  storageBucket: "__ESA_SUPABASE_STORAGE_BUCKET__",
  contentDigest: "__ESA_CONTENT_TOKEN_SHA256__",
  adminPassword: "__ESA_ADMIN_PASSWORD__",
  adminSessionSecret: "__ESA_ADMIN_SESSION_SECRET__",
  deepseekApiKey: "__ESA_DEEPSEEK_API_KEY__",
  deepseekBaseUrl: "__ESA_DEEPSEEK_BASE_URL__",
  deepseekModel: "__ESA_DEEPSEEK_MODEL__"
});

const ADMIN_COOKIE = "lyric_island_admin";
const VOTER_COOKIE = "lyric_island_voter";
const SESSION_SECONDS = 60 * 60 * 24 * 7;
const VOTER_SECONDS = 60 * 60 * 24 * 365;
const MAX_FILES = 3;
const MAX_FILE_SIZE = 15 * 1024 * 1024;
const MAX_TOTAL_SIZE = 30 * 1024 * 1024;
const DEFAULT_PUBLIC_PREVIEW_LIMIT = 20;
const MAX_PUBLIC_PREVIEW_LIMIT = 50;
const REVIEW_META_PREFIX = "[[lyric-island-review:v1]]";
const FEATURE_CONTENT_VERSION = "__FEATURE_CONTENT_V1__";
const LEGACY_FEATURE_RELEASE_VERSION = "早期更新";
const FEATURE_CONTENT_SECTION_LIMIT = 120;
const AUDIT_VERSION = "__AUDIT_LOG_V1__";
const RELEASE_PREVIEW_SCHEMA_VERSION = 3;
const RELEASE_PREVIEW_PROGRESS_ANCHORS = [0, 10, 30, 50, 65, 80, 90, 95];
const KNOWN_V32_NOTE_ZH = "新版本的主要功能已基本完成，目前正在进一步优化性能、功耗与长期运行体验，发布时间调整至本月内。";
const DEFAULT_FEATURE_CONTENT = JSON.parse("__ESA_FEATURE_CONTENT_JSON__");
const DEFAULT_RELEASE_PREVIEW = JSON.parse("__ESA_RELEASE_PREVIEW_JSON__");
const ALLOWED_MIME_TYPES = new Set([
  "image/jpeg",
  "image/png",
  "image/webp",
  "image/gif",
  "video/mp4",
  "video/webm",
  "video/quicktime"
]);

function decodeReviewMeta(value) {
  if (!value || !value.startsWith(REVIEW_META_PREFIX)) {
    return {
      developer_reply: value || null,
      is_flagged: false,
      is_public: false,
      source: null
    };
  }
  try {
    const parsed = JSON.parse(value.slice(REVIEW_META_PREFIX.length));
    const submitted = parsed.submitted && typeof parsed.submitted === "object"
      ? parsed.submitted
      : null;
    return {
      developer_reply: typeof parsed.reply === "string" && parsed.reply ? parsed.reply : null,
      is_flagged: parsed.flagged === true,
      is_public: parsed.public === true,
      source: submitted && typeof submitted.visitor_hash === "string"
          ? {
            visitor_hash: submitted.visitor_hash,
            ip_address: typeof submitted.ip_address === "string" ? submitted.ip_address : null,
            ip_source: typeof submitted.ip_source === "string" ? submitted.ip_source : null,
            country: typeof submitted.country === "string" ? submitted.country : null,
            region: typeof submitted.region === "string" ? submitted.region : null,
            city: typeof submitted.city === "string" ? submitted.city : null,
            user_agent: typeof submitted.user_agent === "string" ? submitted.user_agent : null,
            accept_language: typeof submitted.accept_language === "string" ? submitted.accept_language : null,
            request_id: typeof submitted.request_id === "string" ? submitted.request_id : null,
            forwarded_for: typeof submitted.forwarded_for === "string" ? submitted.forwarded_for : null,
            referrer: typeof submitted.referrer === "string" ? submitted.referrer : null
          }
        : null
    };
  } catch {
    return {
      developer_reply: null,
      is_flagged: false,
      is_public: false,
      source: null
    };
  }
}

function encodeReviewMeta(meta) {
  return `${REVIEW_META_PREFIX}${JSON.stringify({
    reply: meta.developer_reply || "",
    flagged: meta.is_flagged === true,
    public: meta.is_public === true,
    submitted: meta.source || null
  })}`;
}

function toSubmission(row) {
  const { reviewer_note, ...submission } = row;
  const meta = decodeReviewMeta(reviewer_note);
  return {
    ...submission,
    developer_reply: meta.developer_reply,
    is_flagged: meta.is_flagged,
    is_public: meta.is_public
  };
}

function cleanFeatureText(value, max) {
  return typeof value === "string" ? value.trim().slice(0, max) : "";
}

function cleanFeatureLines(value, maxLength) {
  return Array.isArray(value)
    ? value
        .filter((item) => typeof item === "string")
        .map((item) => item.trim().slice(0, maxLength))
        .filter(Boolean)
    : [];
}

function sanitizeAppUpdatePrompt(value) {
  const source = value && typeof value === "object" ? value : {};
  return {
    enabled: source.enabled === true,
    release_version: cleanFeatureText(source.release_version, 40),
    content_zh: cleanFeatureText(source.content_zh, 4000),
    content_en: cleanFeatureText(source.content_en, 4000),
    content_zh_tw: cleanFeatureText(source.content_zh_tw, 4000),
    content_ja: cleanFeatureText(source.content_ja, 4000)
  };
}

function sanitizeFeatureContent(value) {
  const source = value && typeof value === "object" ? value : {};
  const summary = source.summary && typeof source.summary === "object"
    ? source.summary
    : {};
  const sections = (Array.isArray(source.sections) ? source.sections : [])
    .filter((item) => item && typeof item === "object")
    .slice(0, FEATURE_CONTENT_SECTION_LIMIT)
    .map((item, index) => {
      const titleZh = cleanFeatureText(item.title_zh, 160);
      const titleEn = cleanFeatureText(item.title_en, 160);
      const bodyZh = cleanFeatureText(item.body_zh, 1200);
      const bodyEn = cleanFeatureText(item.body_en, 1200);
      const itemsZh = cleanFeatureLines(item.items_zh, 240);
      const itemsEn = cleanFeatureLines(item.items_en, 240);
      const itemsZhTw = cleanFeatureLines(item.items_zh_tw, 240);
      const itemsJa = cleanFeatureLines(item.items_ja, 240);
      const releaseVersion = cleanFeatureText(item.release_version, 40) || LEGACY_FEATURE_RELEASE_VERSION;
      return {
        id: cleanFeatureText(item.id, 80) || `feature-${String(index + 1).padStart(2, "0")}`,
        release_version: releaseVersion,
        major_version: majorVersionOf(releaseVersion),
        title_zh: titleZh,
        title_en: titleEn,
        title_zh_tw: cleanFeatureText(item.title_zh_tw, 160) || titleZh,
        title_ja: cleanFeatureText(item.title_ja, 160) || titleEn || titleZh,
        body_zh: bodyZh,
        body_en: bodyEn,
        body_zh_tw: cleanFeatureText(item.body_zh_tw, 1200) || bodyZh,
        body_ja: cleanFeatureText(item.body_ja, 1200) || bodyEn || bodyZh,
        items_zh: itemsZh,
        items_en: itemsEn,
        items_zh_tw: itemsZhTw.length ? itemsZhTw : itemsZh,
        items_ja: itemsJa.length ? itemsJa : (itemsEn.length ? itemsEn : itemsZh),
        visible: item.visible !== false
      };
    })
    .filter((item) => item.title_zh || item.title_en);
  const sourceVersions = Array.isArray(source.versions) ? source.versions : [];
  const versions = [...sourceVersions, ...sections.map((section) => section.release_version)]
    .map((value) => cleanFeatureText(value, 40))
    .filter((value) => value && value !== LEGACY_FEATURE_RELEASE_VERSION && /^v\d+\.\d+\.\d+$/i.test(value));
  const summaryLabelZh = cleanFeatureText(summary.label_zh, 80) || DEFAULT_FEATURE_CONTENT.summary.label_zh;
  const summaryLabelEn = cleanFeatureText(summary.label_en, 80) || DEFAULT_FEATURE_CONTENT.summary.label_en;
  const summaryItemsZh = cleanFeatureLines(summary.items_zh, 200);
  const summaryItemsEn = cleanFeatureLines(summary.items_en, 200);
  const summaryItemsZhTw = cleanFeatureLines(summary.items_zh_tw, 200);
  const summaryItemsJa = cleanFeatureLines(summary.items_ja, 200);
  return {
    update_prompt: sanitizeAppUpdatePrompt(source.update_prompt),
    versions: [...new Set(versions)],
    summary: {
      label_zh: summaryLabelZh,
      label_en: summaryLabelEn,
      label_zh_tw: cleanFeatureText(summary.label_zh_tw, 80) || summaryLabelZh,
      label_ja: cleanFeatureText(summary.label_ja, 80) || summaryLabelEn || summaryLabelZh,
      items_zh: summaryItemsZh,
      items_en: summaryItemsEn,
      items_zh_tw: summaryItemsZhTw.length ? summaryItemsZhTw : summaryItemsZh,
      items_ja: summaryItemsJa.length ? summaryItemsJa : (summaryItemsEn.length ? summaryItemsEn : summaryItemsZh),
      visible: summary.visible !== false
    },
    sections
  };
}

const publicLyricsDisclosure = {
  zh: "在线歌词由第三方来源按需获取。",
  zhTw: "在線歌詞由第三方來源按需獲取。",
  en: "Online lyrics are fetched on demand from third-party sources.",
  ja: "オンライン歌詞は、第三者の提供元から必要に応じて取得します。"
};

function redactLyricSourceDetails(items, pattern, disclosure) {
  const retained = items.filter((item) => !pattern.test(item) && item !== disclosure);
  return retained.length === items.length ? items : [disclosure, ...retained];
}

function redactLyricSourceText(value, pattern, disclosure) {
  return value === disclosure || !pattern.test(value) ? value : disclosure;
}

const lyricSourcePatterns = {
  zh: /歌词来源|歌词源|LRCLIB/i,
  zhTw: /歌[词詞](?:来源|來源|源)|LRCLIB/i,
  en: /\blyric (?:source|provider)s?\b|\bLRCLIB\b/i,
  ja: /歌詞(?:ソース|提供元)|\blyric (?:source|provider)s?\b|\bLRCLIB\b/i
};

function publicFeatureContent(content) {
  return {
    ...content,
    summary: {
      ...content.summary,
      label_zh: redactLyricSourceText(content.summary.label_zh, lyricSourcePatterns.zh, publicLyricsDisclosure.zh),
      label_zh_tw: redactLyricSourceText(content.summary.label_zh_tw, lyricSourcePatterns.zhTw, publicLyricsDisclosure.zhTw),
      label_en: redactLyricSourceText(content.summary.label_en, lyricSourcePatterns.en, publicLyricsDisclosure.en),
      label_ja: redactLyricSourceText(content.summary.label_ja, lyricSourcePatterns.ja, publicLyricsDisclosure.ja),
      items_zh: redactLyricSourceDetails(content.summary.items_zh, lyricSourcePatterns.zh, publicLyricsDisclosure.zh),
      items_zh_tw: redactLyricSourceDetails(content.summary.items_zh_tw, lyricSourcePatterns.zhTw, publicLyricsDisclosure.zhTw),
      items_en: redactLyricSourceDetails(content.summary.items_en, lyricSourcePatterns.en, publicLyricsDisclosure.en),
      items_ja: redactLyricSourceDetails(content.summary.items_ja, lyricSourcePatterns.ja, publicLyricsDisclosure.ja)
    },
    sections: content.sections.map((section) => ({
      ...section,
      title_zh: redactLyricSourceText(section.title_zh, lyricSourcePatterns.zh, publicLyricsDisclosure.zh),
      title_zh_tw: redactLyricSourceText(section.title_zh_tw, lyricSourcePatterns.zhTw, publicLyricsDisclosure.zhTw),
      title_en: redactLyricSourceText(section.title_en, lyricSourcePatterns.en, publicLyricsDisclosure.en),
      title_ja: redactLyricSourceText(section.title_ja, lyricSourcePatterns.ja, publicLyricsDisclosure.ja),
      body_zh: redactLyricSourceText(section.body_zh, lyricSourcePatterns.zh, publicLyricsDisclosure.zh),
      body_zh_tw: redactLyricSourceText(section.body_zh_tw, lyricSourcePatterns.zhTw, publicLyricsDisclosure.zhTw),
      body_en: redactLyricSourceText(section.body_en, lyricSourcePatterns.en, publicLyricsDisclosure.en),
      body_ja: redactLyricSourceText(section.body_ja, lyricSourcePatterns.ja, publicLyricsDisclosure.ja),
      items_zh: redactLyricSourceDetails(section.items_zh, lyricSourcePatterns.zh, publicLyricsDisclosure.zh),
      items_zh_tw: redactLyricSourceDetails(section.items_zh_tw, lyricSourcePatterns.zhTw, publicLyricsDisclosure.zhTw),
      items_en: redactLyricSourceDetails(section.items_en, lyricSourcePatterns.en, publicLyricsDisclosure.en),
      items_ja: redactLyricSourceDetails(section.items_ja, lyricSourcePatterns.ja, publicLyricsDisclosure.ja)
    }))
  };
}

function isFeatureReleaseVersion(value) {
  return value === LEGACY_FEATURE_RELEASE_VERSION || /^v\d+\.\d+\.\d+$/i.test(String(value || "").trim());
}

function firstPreviewText(...values) {
  for (const value of values) {
    if (typeof value === "string" && value.trim()) return value.trim();
  }
  return "";
}

function previewLines(value) {
  return Array.isArray(value)
    ? value
        .filter((item) => typeof item === "string")
        .map((item) => item.trim())
        .filter(Boolean)
    : [];
}

function firstPreviewLines(...values) {
  for (const value of values) {
    const lines = previewLines(value);
    if (lines.length) return lines;
  }
  return [];
}

function splitPreviewItems(value) {
  if (typeof value !== "string") return [];
  return value
    .split(/\r?\n|[；;]/)
    .map((item) => item.replace(/^\s*(?:[-–—*•·]|\d+[.)、])\s*/, "").trim())
    .filter(Boolean);
}

function safePreviewProgress(value) {
  if (typeof value !== "number" || !Number.isFinite(value)) return 0;
  const rounded = Math.min(100, Math.max(0, Math.round(value)));
  if (rounded === 100) return 100;
  return [...RELEASE_PREVIEW_PROGRESS_ANCHORS].reverse().find((anchor) => anchor <= rounded) ?? 0;
}

function safePreviewStage(value, progress) {
  if (progress !== 100) return "development";
  if (value === "ready") return "ready";
  return "testing";
}

function stableLegacyPreviewFeatureId(previewId, content, position) {
  let hash = 2166136261;
  const source = `${previewId}\u0000${content}\u0000${position}`;
  for (let index = 0; index < source.length; index += 1) {
    hash ^= source.charCodeAt(index);
    hash = Math.imul(hash, 16777619);
  }
  return `legacy-${(hash >>> 0).toString(36)}`;
}

const SAFE_LEGACY_PREVIEW_MIGRATIONS = {
  "新增省电模式，进一步降低后台资源占用。": { title: "省电模式", description: "进一步降低后台资源占用。", display_group: "featured" },
  "进一步降低后台资源占用。": { title: "省电模式", description: "进一步降低后台资源占用。", display_group: "featured" },
  "新增逐字追踪，让歌词随演唱进度逐字呈现，带来更自然的跟唱体验。": { title: "逐字跟随", description: "歌词随着演唱进度逐字呈现，带来更自然的跟唱体验。", display_group: "featured" },
  "新增逐字跟随，让歌词随演唱进度逐字呈现，带来更自然的跟唱体验。": { title: "逐字跟随", description: "歌词随着演唱进度逐字呈现，带来更自然的跟唱体验。", display_group: "featured" },
  "歌词随着演唱进度逐字呈现，带来更自然的跟唱体验。": { title: "逐字跟随", description: "歌词随着演唱进度逐字呈现，带来更自然的跟唱体验。", display_group: "featured" },
  "新增歌词坞，让当前歌词直接呈现在 Windows 任务栏。": { title: "歌词坞", description: "让当前歌词直接呈现在 Windows 任务栏。", display_group: "featured" },
  "让当前歌词直接呈现在 Windows 任务栏。": { title: "歌词坞", description: "让当前歌词直接呈现在 Windows 任务栏。", display_group: "featured" },
  "新增重新匹配歌词，支持手动刷新并重新匹配当前歌词。": { title: "重新匹配歌词", description: "支持手动刷新并重新匹配当前歌词。", display_group: "featured" },
  "支持手动刷新并重新匹配当前歌词。": { title: "重新匹配歌词", description: "支持手动刷新并重新匹配当前歌词。", display_group: "featured" },
  "支持手动刷新并重新匹配歌词。": { title: "重新匹配歌词", description: "支持手动刷新并重新匹配当前歌词。", display_group: "featured" },
  "优化歌词匹配逻辑，减少歌词与当前歌曲不一致的情况。": { title: "歌词匹配", description: "优化歌词匹配逻辑，减少歌词与当前歌曲不一致的情况。", display_group: "improvement" },
  "支持全屏应用运行时自动隐藏歌词岛。": { title: "全屏体验", description: "支持全屏应用运行时自动隐藏歌词岛。", display_group: "improvement" },
  "接入更多歌词来源，进一步提升歌词与翻译的覆盖范围。": { title: "更多歌词来源", description: "接入更多歌词来源，进一步提升歌词与翻译的覆盖范围。", display_group: "improvement" },
  "持续优化性能、功耗与长期运行稳定性。": { title: "性能与稳定性", description: "持续优化性能、功耗与长期运行稳定性。", display_group: "improvement" },
  "支持更多歌词岛形状与自定义轮廓。": { title: "更多歌词岛形状", description: "支持更多歌词岛形状与自定义轮廓。", display_group: "future", target_version: "V3.3" },
  "更多歌词岛形状与自定义轮廓计划于 V3.3 带来。": { title: "更多歌词岛形状", description: "支持更多歌词岛形状与自定义轮廓。", display_group: "future", target_version: "V3.3" },
  "支持模块字体与主题色独立设置。": { title: "模块个性化", description: "支持模块字体与主题色独立设置。", display_group: "future", target_version: "V3.3" },
  "模块字体与主题色的独立设置计划于 V3.3 带来。": { title: "模块个性化", description: "支持模块字体与主题色独立设置。", display_group: "future", target_version: "V3.3" }
};

function safeLegacyPreviewMigration(version, contentZh) {
  return /^v?3\.[23](?:\D|$)/i.test(String(version || "").trim())
    ? SAFE_LEGACY_PREVIEW_MIGRATIONS[contentZh] || null
    : null;
}

function legacyPreviewContent(title, description) {
  return title && description ? `${title} — ${description}` : title || description;
}

function sanitizeReleasePreviewFeature(value, fallbackOrder, previewVersion = "") {
  if (!value || typeof value !== "object") return null;
  const id = firstPreviewText(value.id).slice(0, 120);
  const legacyZh = firstPreviewText(value.content_zh).slice(0, 2400);
  const legacyEn = firstPreviewText(value.content_en).slice(0, 2400);
  const legacyZhTw = firstPreviewText(value.content_zh_tw).slice(0, 2400);
  const legacyJa = firstPreviewText(value.content_ja).slice(0, 2400);
  const migration = safeLegacyPreviewMigration(previewVersion, legacyZh);
  const titleZh = firstPreviewText(value.title_zh).slice(0, 180) || migration?.title || "";
  const titleEn = firstPreviewText(value.title_en).slice(0, 180);
  const titleZhTw = firstPreviewText(value.title_zh_tw).slice(0, 180);
  const titleJa = firstPreviewText(value.title_ja).slice(0, 180);
  const hasOwn = (field) => Object.prototype.hasOwnProperty.call(value, field);
  const descriptionZh = hasOwn("description_zh")
    ? firstPreviewText(value.description_zh).slice(0, 2400)
    : migration?.description || legacyZh;
  const descriptionEn = hasOwn("description_en") ? firstPreviewText(value.description_en).slice(0, 2400) : legacyEn;
  const descriptionZhTw = hasOwn("description_zh_tw") ? firstPreviewText(value.description_zh_tw).slice(0, 2400) : legacyZhTw;
  const descriptionJa = hasOwn("description_ja") ? firstPreviewText(value.description_ja).slice(0, 2400) : legacyJa;
  if (!id || ![
    titleZh, titleEn, titleZhTw, titleJa,
    descriptionZh, descriptionEn, descriptionZhTw, descriptionJa
  ].some(Boolean)) return null;
  const rawOrder = typeof value.sort_order === "number" && Number.isFinite(value.sort_order)
    ? Math.round(value.sort_order)
    : fallbackOrder;
  const progress = safePreviewProgress(value.progress);
  const displayGroup = value.display_group === "improvement" || value.display_group === "future"
    ? value.display_group
    : migration?.display_group || "featured";
  const targetVersion = displayGroup === "future"
    ? firstPreviewText(value.target_version).slice(0, 40) || migration?.target_version || previewVersion
    : "";
  return {
    id,
    sort_order: Math.max(0, rawOrder),
    progress,
    stage: safePreviewStage(value.stage, progress),
    display_group: displayGroup,
    target_version: targetVersion,
    title_zh: titleZh,
    title_en: titleEn,
    title_zh_tw: titleZhTw,
    title_ja: titleJa,
    description_zh: descriptionZh,
    description_en: descriptionEn,
    description_zh_tw: descriptionZhTw,
    description_ja: descriptionJa,
    content_zh: legacyZh || legacyPreviewContent(titleZh, descriptionZh),
    content_en: legacyEn || legacyPreviewContent(titleEn, descriptionEn),
    content_zh_tw: legacyZhTw || legacyPreviewContent(titleZhTw, descriptionZhTw),
    content_ja: legacyJa || legacyPreviewContent(titleJa, descriptionJa)
  };
}

function structuredReleasePreviewFeatures(value, previewVersion = "") {
  if (!value || typeof value !== "object") return null;
  const candidate = Array.isArray(value)
    ? value.find((item) => item && typeof item === "object" && !Array.isArray(item))
    : value;
  if (!candidate || ![2, RELEASE_PREVIEW_SCHEMA_VERSION].includes(candidate.schema_version) || !Array.isArray(candidate.features)) return null;
  const usedIds = new Set();
  return candidate.features
    .map((feature, index) => sanitizeReleasePreviewFeature(feature, index + 1, previewVersion))
    .filter((feature) => feature && !usedIds.has(feature.id) && (usedIds.add(feature.id), true))
    .sort((left, right) => left.sort_order - right.sort_order)
    .map((feature, index) => ({ ...feature, sort_order: index + 1 }));
}

function releasePreviewFeatureFromLegacy(previewId, previewVersion, index, zh, en, zhTw, ja) {
  const primary = zh[index] || en[index] || zhTw[index] || ja[index] || `feature-${index + 1}`;
  const migration = safeLegacyPreviewMigration(previewVersion, zh[index] || "");
  const descriptionZh = migration?.description || zh[index] || "";
  const displayGroup = migration?.display_group || "featured";
  return {
    id: stableLegacyPreviewFeatureId(previewId, primary, index),
    sort_order: index + 1,
    progress: 0,
    stage: "development",
    display_group: displayGroup,
    target_version: displayGroup === "future" ? migration?.target_version || previewVersion : "",
    title_zh: migration?.title || "",
    title_en: "",
    title_zh_tw: "",
    title_ja: "",
    description_zh: descriptionZh,
    description_en: en[index] || "",
    description_zh_tw: zhTw[index] || "",
    description_ja: ja[index] || "",
    content_zh: zh[index] || "",
    content_en: en[index] || "",
    content_zh_tw: zhTw[index] || "",
    content_ja: ja[index] || ""
  };
}

function normalizeReleasePreviewContent(preview) {
  const previewVersion = firstPreviewText(preview.version).slice(0, 40);
  const storedFeatures = structuredReleasePreviewFeatures(preview.highlights_zh, previewVersion);
  if (storedFeatures) {
    return {
      note_zh: firstPreviewText(preview.body_zh),
      note_en: firstPreviewText(preview.body_en),
      note_zh_tw: firstPreviewText(preview.body_zh_tw),
      note_ja: firstPreviewText(preview.body_ja),
      features: storedFeatures
    };
  }

  const previewId = firstPreviewText(preview.id).slice(0, 160) || "release-preview";
  const highlightZh = previewLines(preview.highlights_zh);
  const highlightEn = previewLines(preview.highlights_en);
  const highlightZhTw = previewLines(preview.highlights_zh_tw);
  const highlightJa = previewLines(preview.highlights_ja);
  if (highlightZh.length || highlightEn.length || highlightZhTw.length || highlightJa.length) {
    const length = Math.max(highlightZh.length, highlightEn.length, highlightZhTw.length, highlightJa.length);
    return {
      note_zh: firstPreviewText(preview.body_zh),
      note_en: firstPreviewText(preview.body_en),
      note_zh_tw: firstPreviewText(preview.body_zh_tw),
      note_ja: firstPreviewText(preview.body_ja),
      features: Array.from({ length }, (_, index) =>
        releasePreviewFeatureFromLegacy(previewId, previewVersion, index, highlightZh, highlightEn, highlightZhTw, highlightJa)
      )
    };
  }

  const bodyZh = splitPreviewItems(preview.body_zh);
  const bodyEn = splitPreviewItems(preview.body_en);
  const bodyZhTw = splitPreviewItems(preview.body_zh_tw);
  const bodyJa = splitPreviewItems(preview.body_ja);
  const knownNote = bodyZh[0] === KNOWN_V32_NOTE_ZH;
  const zh = knownNote ? bodyZh.slice(1) : bodyZh;
  const en = knownNote ? bodyEn.slice(1) : bodyEn;
  const zhTw = knownNote ? bodyZhTw.slice(1) : bodyZhTw;
  const ja = knownNote ? bodyJa.slice(1) : bodyJa;
  const length = Math.max(zh.length, en.length, zhTw.length, ja.length);
  return {
    note_zh: knownNote ? bodyZh[0] : "",
    note_en: knownNote ? (bodyEn[0] || "") : "",
    note_zh_tw: knownNote ? (bodyZhTw[0] || "") : "",
    note_ja: knownNote ? (bodyJa[0] || "") : "",
    features: Array.from({ length }, (_, index) =>
      releasePreviewFeatureFromLegacy(previewId, previewVersion, index, zh, en, zhTw, ja)
    )
  };
}

function localizedReleasePreviewFeature(feature, locale) {
  if (locale === "zh") return feature.content_zh;
  if (locale === "zhHant") return feature.content_zh_tw || feature.content_zh;
  if (locale === "ja") return feature.content_ja || feature.content_en || feature.content_zh;
  return feature.content_en || feature.content_zh;
}

function normalizeReleasePreview(preview) {
  const titleZh = firstPreviewText(preview.title_zh);
  const titleEn = firstPreviewText(preview.title_en, titleZh);
  const bodyZh = firstPreviewText(preview.body_zh);
  const bodyEn = firstPreviewText(preview.body_en, bodyZh);
  const content = normalizeReleasePreviewContent(preview);
  const structured = structuredReleasePreviewFeatures(preview.highlights_zh, preview.version) !== null;
  const highlightsZh = content.features.map((feature) => localizedReleasePreviewFeature(feature, "zh")).filter(Boolean);
  const highlightsEn = content.features.map((feature) => localizedReleasePreviewFeature(feature, "en")).filter(Boolean);
  const highlightsZhTw = content.features.map((feature) => localizedReleasePreviewFeature(feature, "zhHant")).filter(Boolean);
  const highlightsJa = content.features.map((feature) => localizedReleasePreviewFeature(feature, "ja")).filter(Boolean);
  return {
    ...preview,
    title_zh: titleZh,
    title_en: titleEn,
    title_zh_tw: firstPreviewText(preview.title_zh_tw, titleZh),
    title_ja: firstPreviewText(preview.title_ja, titleEn, titleZh),
    body_zh: bodyZh,
    body_en: bodyEn,
    body_zh_tw: firstPreviewText(preview.body_zh_tw, bodyZh),
    body_ja: firstPreviewText(preview.body_ja, bodyEn, bodyZh),
    highlights_zh: structured ? highlightsZh : previewLines(preview.highlights_zh),
    highlights_en: structured ? highlightsEn : firstPreviewLines(preview.highlights_en, preview.highlights_zh),
    highlights_zh_tw: structured ? highlightsZhTw : firstPreviewLines(preview.highlights_zh_tw, preview.highlights_zh),
    highlights_ja: structured ? highlightsJa : firstPreviewLines(preview.highlights_ja, preview.highlights_en, preview.highlights_zh),
    ...content,
    major_version: majorVersionOf(preview.version)
  };
}

function majorVersionOf(version) {
  const match = typeof version === "string" ? version.trim().match(/^v?\s*(\d+)/i) : null;
  return match ? `V${match[1]}` : "OTHER";
}

function parsePublicPreviewPageOptions(request) {
  const url = new URL(request.url);
  const rawLimit = url.searchParams.get("preview_limit");
  const parsedLimit = rawLimit ? Number.parseInt(rawLimit, 10) : DEFAULT_PUBLIC_PREVIEW_LIMIT;
  const limit = Number.isInteger(parsedLimit)
    ? Math.min(Math.max(parsedLimit, 1), MAX_PUBLIC_PREVIEW_LIMIT)
    : DEFAULT_PUBLIC_PREVIEW_LIMIT;
  const rawCursor = url.searchParams.get("preview_cursor");
  if (!rawCursor) return { limit };
  const [rawPublishedAt, rawId, ...extra] = rawCursor.split("~");
  let publishedAt = "";
  let id = "";
  try {
    publishedAt = decodeURIComponent(rawPublishedAt || "");
    id = decodeURIComponent(rawId || "");
  } catch {
    throw new Error("Invalid preview cursor");
  }
  if (extra.length || !publishedAt || !id || id.length > 128 || Number.isNaN(Date.parse(publishedAt))) {
    throw new Error("Invalid preview cursor");
  }
  return { limit, cursor: { publishedAt, id } };
}

function publicPreviewCursor(preview) {
  if (!preview || !preview.published_at) return null;
  return `${encodeURIComponent(preview.published_at)}~${encodeURIComponent(preview.id)}`;
}

function publicPreviewPath(options) {
  const params = new URLSearchParams({
    select: "*",
    status: "eq.published",
    order: "published_at.desc,id.desc",
    limit: String(options.limit + 1)
  });
  if (options.cursor) {
    const { publishedAt, id } = options.cursor;
    params.set("or", `(published_at.lt.${publishedAt},and(published_at.eq.${publishedAt},id.lt.${id}))`);
  }
  return `/rest/v1/release_previews?${params.toString()}`;
}

function json(data, status = 200, extraHeaders = {}) {
  return new Response(JSON.stringify(data), {
    status,
    headers: {
      "Content-Type": "application/json; charset=utf-8",
      "Cache-Control": "no-store",
      "X-Content-Type-Options": "nosniff",
      ...extraHeaders
    }
  });
}

function jsonError(message, status = 400) {
  return json({ error: message }, status);
}

function normalizedSupabaseUrl() {
  return CONFIG.supabaseUrl.replace(/\/$/, "");
}

function requireSupabase() {
  if (!CONFIG.supabaseUrl || !CONFIG.supabaseKey) {
    throw new Error("Submission storage is not configured");
  }
}

function supabaseHeaders(prefer) {
  requireSupabase();
  return {
    apikey: CONFIG.supabaseKey,
    // Current sb_secret_ keys are opaque API keys, not JWT bearer tokens.
    // Keep Authorization only for the legacy JWT-based service_role key.
    ...(CONFIG.supabaseKey.startsWith("sb_")
      ? {}
      : { Authorization: `Bearer ${CONFIG.supabaseKey}` }),
    "Content-Type": "application/json",
    ...(prefer ? { Prefer: prefer } : {})
  };
}

async function supabase(path, init = {}) {
  requireSupabase();
  const response = await fetch(`${normalizedSupabaseUrl()}${path}`, {
    ...init,
    headers: {
      ...supabaseHeaders(),
      ...(init.headers || {})
    }
  });
  if (!response.ok) {
    const detail = await response.text();
    throw new Error(`Supabase request failed (${response.status}): ${detail.slice(0, 200)}`);
  }
  if (response.status === 204) return undefined;
  const body = await response.text();
  return body ? JSON.parse(body) : undefined;
}

function readCookie(request, name) {
  const cookie = request.headers.get("cookie") || "";
  const prefix = `${name}=`;
  const part = cookie
    .split(";")
    .map((value) => value.trim())
    .find((value) => value.startsWith(prefix));
  return part ? part.slice(prefix.length) : undefined;
}

function bytesToHex(buffer) {
  return Array.from(new Uint8Array(buffer), (byte) =>
    byte.toString(16).padStart(2, "0")
  ).join("");
}

function constantTimeEqual(left, right) {
  if (left.length !== right.length) return false;
  let mismatch = 0;
  for (let index = 0; index < left.length; index += 1) {
    mismatch |= left.charCodeAt(index) ^ right.charCodeAt(index);
  }
  return mismatch === 0;
}

async function sha256(value) {
  return bytesToHex(
    await crypto.subtle.digest("SHA-256", new TextEncoder().encode(value))
  );
}

function clientAddress(request) {
  const candidates = [
    ["ali-cdn-real-ip", request.headers.get("ali-cdn-real-ip")],
    ["true-client-ip", request.headers.get("true-client-ip")],
    ["cf-connecting-ip", request.headers.get("cf-connecting-ip")],
    ["ali-real-client-ip", request.headers.get("ali-real-client-ip")],
    ["x-real-ip", request.headers.get("x-real-ip")],
    ["x-forwarded-for", (request.headers.get("x-forwarded-for") || "").split(",")[0]]
  ];
  for (const [source, rawValue] of candidates) {
    const value = (rawValue || "").trim();
    if (value && value.length <= 128 && /^[0-9a-f:.]+$/i.test(value)) {
      return { address: value, source };
    }
  }
  return { address: "unknown", source: null };
}

async function accessVisitorHash(request) {
  if (!CONFIG.adminSessionSecret) throw new Error("ADMIN_SESSION_SECRET is not configured");
  const encoder = new TextEncoder();
  const key = await crypto.subtle.importKey(
    "raw",
    encoder.encode(CONFIG.adminSessionSecret),
    { name: "HMAC", hash: "SHA-256" },
    false,
    ["sign"]
  );
  return bytesToHex(
    await crypto.subtle.sign(
      "HMAC",
      key,
      encoder.encode(`access-log:${clientAddress(request).address}`)
    )
  );
}

function cleanAccessPath(value, request) {
  const fallback = new URL(request.url);
  if (typeof value !== "string" || !value.startsWith("/")) return fallback.pathname.slice(0, 500);
  try {
    const url = new URL(value, request.url);
    for (const [key] of url.searchParams) {
      if (/token|password|secret|code|email|auth|key/i.test(key)) {
        url.searchParams.set(key, "[redacted]");
      }
    }
    return `${url.pathname}${url.search}`.slice(0, 500);
  } catch {
    return fallback.pathname.slice(0, 500);
  }
}

function accessCountry(request) {
  return (
    request.headers.get("ali-ip-country") ||
    request.headers.get("client-ip-geo-location") ||
    request.headers.get("x-vercel-ip-country") ||
    request.headers.get("cf-ipcountry") ||
    request.headers.get("x-country-code") ||
    ""
  ).slice(0, 8) || null;
}

async function accessEventSource(request) {
  const client = clientAddress(request);
  return {
    visitor_hash: await accessVisitorHash(request),
    ip_address: client.address === "unknown" ? null : client.address,
    ip_source: client.source,
    country: accessCountry(request),
    region: (
      request.headers.get("ali-ip-region") ||
      request.headers.get("x-vercel-ip-country-region") ||
      request.headers.get("cf-region") ||
      ""
    ).slice(0, 80) || null,
    city: (
      request.headers.get("ali-ip-city") ||
      request.headers.get("x-vercel-ip-city") ||
      request.headers.get("cf-ipcity") ||
      ""
    ).slice(0, 120) || null,
    user_agent: (request.headers.get("user-agent") || "").slice(0, 500) || null,
    accept_language: (request.headers.get("accept-language") || "").slice(0, 300) || null,
    request_id: (
      request.headers.get("x-request-id") ||
      request.headers.get("x-trace-id") ||
      request.headers.get("eagleeye-traceid") ||
      ""
    ).slice(0, 160) || null,
    forwarded_for: (request.headers.get("x-forwarded-for") || "").slice(0, 500) || null,
    referrer: (request.headers.get("referer") || "").slice(0, 800) || null
  };
}

async function safeAccessEventSource(request) {
  try {
    return await accessEventSource(request);
  } catch {
    return null;
  }
}

async function recordAccessEvent(request, input) {
  const source = await accessEventSource(request);
  const path = cleanAccessPath(input.path, request);
  const method = (input.method || request.method).slice(0, 12);
  const severity = input.severity || "normal";
  await supabase("/rest/v1/release_previews", {
    method: "POST",
    headers: supabaseHeaders("return=minimal"),
    body: JSON.stringify({
      version: AUDIT_VERSION,
      title_zh: input.eventType.slice(0, 80),
      title_en: severity,
      body_zh: path,
      body_en: method,
      highlights_zh: {
        scope: input.scope,
        status_code: input.statusCode == null ? null : input.statusCode,
        ...source,
        referrer: (input.referrer || source.referrer || "").slice(0, 800) || null,
        details: input.details || {}
      },
      highlights_en: [],
      target_date: null,
      status: "draft",
      published_at: null
    })
  });
}

async function safeRecordAccessEvent(request, input) {
  try {
    await recordAccessEvent(request, input);
  } catch {
    // Access logging must not break the request being audited.
  }
}

async function signAdminSession(value) {
  if (!CONFIG.adminSessionSecret || CONFIG.adminSessionSecret.length < 24) {
    throw new Error("ADMIN_SESSION_SECRET is not configured");
  }
  const key = await crypto.subtle.importKey(
    "raw",
    new TextEncoder().encode(CONFIG.adminSessionSecret),
    { name: "HMAC", hash: "SHA-256" },
    false,
    ["sign"]
  );
  return bytesToHex(
    await crypto.subtle.sign("HMAC", key, new TextEncoder().encode(value))
  );
}

async function verifyAdminPassword(password) {
  if (!CONFIG.adminPassword) {
    throw new Error("ADMIN_PASSWORD is not configured");
  }
  const [actual, expected] = await Promise.all([
    sha256(password),
    sha256(CONFIG.adminPassword)
  ]);
  return constantTimeEqual(actual, expected);
}

async function createAdminSession() {
  const expires = Math.floor(Date.now() / 1000) + SESSION_SECONDS;
  const payload = `${expires}.${crypto.randomUUID()}`;
  return `${payload}.${await signAdminSession(payload)}`;
}

async function isAdminRequest(request) {
  const value = readCookie(request, ADMIN_COOKIE);
  if (!value) return false;
  const [expiresText, nonce, signature] = value.split(".");
  if (!expiresText || !nonce || !signature) return false;
  const expires = Number(expiresText);
  if (!Number.isFinite(expires) || expires <= Date.now() / 1000) return false;
  const expected = await signAdminSession(`${expiresText}.${nonce}`);
  return constantTimeEqual(signature, expected);
}

function adminCookie(value) {
  return `${ADMIN_COOKIE}=${value}; Path=/; HttpOnly; Secure; SameSite=Strict; Max-Age=${SESSION_SECONDS}`;
}

function clearAdminCookie() {
  return `${ADMIN_COOKIE}=; Path=/; HttpOnly; Secure; SameSite=Strict; Max-Age=0`;
}

function voterCookie(value) {
  return `${VOTER_COOKIE}=${value}; Path=/; HttpOnly; Secure; SameSite=Lax; Max-Age=${VOTER_SECONDS}`;
}

function firstForwardedValue(value) {
  return value?.split(",", 1)[0]?.trim() || null;
}

function isSameOrigin(request) {
  const origin = request.headers.get("origin");
  if (!origin) return true;

  try {
    const requestUrl = new URL(request.url);
    const host = firstForwardedValue(request.headers.get("x-forwarded-host"))
      ?? request.headers.get("host")
      ?? requestUrl.host;
    const forwardedProtocol = firstForwardedValue(request.headers.get("x-forwarded-proto"));
    const protocol = forwardedProtocol
      ? `${forwardedProtocol.replace(/:$/, "")}:`
      : requestUrl.protocol;
    const publicOrigin = new URL(`${protocol}//${host}`).origin;

    return new URL(origin).origin === publicOrigin;
  } catch {
    return false;
  }
}

function cleanFileName(name) {
  const extension = name.includes(".") ? `.${name.split(".").pop()}` : "";
  return extension.toLowerCase().replace(/[^.a-z0-9]/g, "").slice(0, 12);
}

async function uploadAttachments(files, submissionId) {
  requireSupabase();
  const attachments = [];
  for (const file of files) {
    const path = `${submissionId}/${crypto.randomUUID()}${cleanFileName(file.name)}`;
    const response = await fetch(
      `${normalizedSupabaseUrl()}/storage/v1/object/${encodeURIComponent(CONFIG.storageBucket)}/${path}`,
      {
        method: "POST",
        headers: {
          apikey: CONFIG.supabaseKey,
          ...(CONFIG.supabaseKey.startsWith("sb_")
            ? {}
            : { Authorization: `Bearer ${CONFIG.supabaseKey}` }),
          "Content-Type": file.type,
          "x-upsert": "false"
        },
        body: file
      }
    );
    if (!response.ok) {
      throw new Error(`Attachment upload failed (${response.status})`);
    }
    attachments.push({
      path,
      name: file.name.slice(0, 180),
      type: file.type,
      size: file.size
    });
  }
  return attachments;
}

async function createSubmission(input) {
  const { source = null, ...submission } = input;
  const rows = await supabase("/rest/v1/incentive_submissions", {
    method: "POST",
    headers: supabaseHeaders("return=representation"),
    body: JSON.stringify({
      ...submission,
      reward_status: "pending",
      reviewer_note: encodeReviewMeta({
        developer_reply: null,
        is_flagged: false,
        is_public: false,
        source
      })
    })
  });
  return toSubmission(rows[0]);
}

async function createSignedUrls(paths) {
  if (!paths.length) return new Map();
  requireSupabase();
  const response = await fetch(
    `${normalizedSupabaseUrl()}/storage/v1/object/sign/${encodeURIComponent(CONFIG.storageBucket)}`,
    {
      method: "POST",
      headers: supabaseHeaders(),
      body: JSON.stringify({ paths, expiresIn: 3600 })
    }
  );
  if (!response.ok) return new Map();
  const rows = await response.json();
  return new Map(
    rows
      .filter((row) => row && row.path && row.signedURL)
      .map((row) => [
        row.path,
        `${normalizedSupabaseUrl()}/storage/v1${row.signedURL}`
      ])
  );
}

async function getPublicIncentives(voterHash, options = {}) {
  const suggestionRequest = (async () => {
    const result = [];
    const pageSize = 100;
    let cursor;
    while (result.length < 24) {
      const params = new URLSearchParams({
        select: "id,kind,nickname,title,body,created_at,updated_at,like_count,attachments,reviewer_note,status",
        status: "eq.accepted",
        order: "updated_at.desc,id.desc",
        limit: String(pageSize)
      });
      if (cursor) {
        params.set("or", `(updated_at.lt.${cursor.updated_at},and(updated_at.eq.${cursor.updated_at},id.lt.${cursor.id}))`);
      }
      const rows = await supabase(
        `/rest/v1/incentive_submissions?${params.toString()}`
      );
      result.push(...rows.filter((row) => decodeReviewMeta(row.reviewer_note).is_public));
      if (rows.length < pageSize) break;
      cursor = rows[rows.length - 1];
    }
    return result.slice(0, 24);
  })();
  const likesRequest = voterHash
    ? supabase(
        `/rest/v1/incentive_likes?select=submission_id&voter_token_hash=eq.${encodeURIComponent(voterHash)}&limit=200`
      )
    : Promise.resolve([]);
  const previewLimit = options.limit || DEFAULT_PUBLIC_PREVIEW_LIMIT;
  const previewRequest = supabase(publicPreviewPath({
    limit: previewLimit,
    cursor: options.cursor
  }));
  const [rows, likedRows, previewRows] = await Promise.all([
    suggestionRequest,
    likesRequest,
    previewRequest
  ]);
  const likedIds = new Set(likedRows.map((row) => row.submission_id));
  const publicRows = rows;
  const firstAttachments = publicRows
    .map((row) => row.attachments && row.attachments[0])
    .filter(Boolean);
  const signedUrls = await createSignedUrls(firstAttachments.map((item) => item.path));
  const suggestions = publicRows.map((row) => {
    const { id, kind, nickname, title, body, created_at, like_count, attachments, reviewer_note } = row;
    const first = attachments && attachments[0];
    const url = first ? signedUrls.get(first.path) : undefined;
    return {
      id,
      kind,
      nickname,
      title,
      body,
      created_at,
      like_count,
      developer_reply: decodeReviewMeta(reviewer_note).developer_reply,
      liked: likedIds.has(id),
      ...(first && url
        ? { attachment: { name: first.name, type: first.type, url } }
        : {})
    };
  });
  const hasMorePreviews = previewRows.length > previewLimit;
  const previews = previewRows.slice(0, previewLimit).map(normalizeReleasePreview);
  return {
    suggestions,
    previews: previews.length || options.cursor
      ? previews
      : [normalizeReleasePreview({
          id: "default-release-preview-v2-1",
          ...DEFAULT_RELEASE_PREVIEW,
          created_at: "2026-07-29T00:00:00.000Z",
          updated_at: "2026-07-29T00:00:00.000Z",
          published_at: "2026-07-29T00:00:00.000Z"
        })],
    next_preview_cursor: hasMorePreviews ? publicPreviewCursor(previewRows[previewLimit - 1]) : null
  };
}

async function toggleSuggestionLike(submissionId, voterTokenHash) {
  const rows = await supabase("/rest/v1/rpc/toggle_incentive_like", {
    method: "POST",
    body: JSON.stringify({
      p_submission_id: submissionId,
      p_voter_token_hash: voterTokenHash
    })
  });
  if (!rows[0]) throw new Error("Suggestion is not available for likes");
  return rows[0];
}

async function listSubmissions() {
  const rows = await supabase(
    "/rest/v1/incentive_submissions?select=*&order=created_at.desc&limit=200"
  );
  const attachments = rows.flatMap((row) => row.attachments || []);
  const signedUrls = await createSignedUrls(attachments.map((item) => item.path));
  return rows.map((storedRow) => {
    const row = toSubmission(storedRow);
    return ({
    ...row,
    attachments: (row.attachments || []).map((attachment) => ({
      ...attachment,
      ...(signedUrls.get(attachment.path)
        ? { signedUrl: signedUrls.get(attachment.path) }
        : {})
    }))
  });});
}

async function updateSubmission(id, changes) {
  const currentRows = await supabase(
    `/rest/v1/incentive_submissions?select=*&id=eq.${encodeURIComponent(id)}&limit=1`
  );
  const current = currentRows[0];
  if (!current) throw new Error("Submission not found");
  const previous = toSubmission(current);
  const currentMeta = decodeReviewMeta(current.reviewer_note);
  const { developer_reply, is_flagged, is_public, ...storedChanges } = changes;
  const effectiveStatus = changes.status || current.status;
  const rows = await supabase(
    `/rest/v1/incentive_submissions?id=eq.${encodeURIComponent(id)}`,
    {
      method: "PATCH",
      headers: supabaseHeaders("return=representation"),
      body: JSON.stringify({
        ...storedChanges,
        reviewer_note: encodeReviewMeta({
          developer_reply: developer_reply !== undefined ? developer_reply : currentMeta.developer_reply,
          is_flagged: is_flagged !== undefined ? is_flagged : currentMeta.is_flagged,
          is_public: effectiveStatus === "accepted"
            ? (is_public !== undefined ? is_public : currentMeta.is_public)
            : false,
          source: currentMeta.source
        }),
        updated_at: new Date().toISOString()
      })
    }
  );
  return { submission: toSubmission(rows[0]), previous };
}

async function deleteSubmission(id) {
  const currentRows = await supabase(
    `/rest/v1/incentive_submissions?select=*&id=eq.${encodeURIComponent(id)}&limit=1`
  );
  const current = currentRows[0];
  if (!current) throw new Error("Submission not found");
  await Promise.allSettled((current.attachments || []).map((attachment) =>
    fetch(
      `${normalizedSupabaseUrl()}/storage/v1/object/${encodeURIComponent(CONFIG.storageBucket)}/${attachment.path}`,
      {
        method: "DELETE",
        headers: {
          apikey: CONFIG.supabaseKey,
          ...(CONFIG.supabaseKey.startsWith("sb_") ? {} : { Authorization: `Bearer ${CONFIG.supabaseKey}` })
        }
      }
    )
  ));
  await supabase(`/rest/v1/incentive_submissions?id=eq.${encodeURIComponent(id)}`, {
    method: "DELETE",
    headers: supabaseHeaders("return=representation")
  });
  return toSubmission(current);
}

async function listAccessLogs() {
  const [auditRows, submissions] = await Promise.all([
    supabase(
      `/rest/v1/release_previews?select=id,title_zh,title_en,body_zh,body_en,highlights_zh,created_at,published_at&version=eq.${encodeURIComponent(AUDIT_VERSION)}&order=created_at.desc&limit=500`
    ),
    supabase(
      "/rest/v1/incentive_submissions?select=id,kind,nickname,title,body,reviewer_note,created_at&order=created_at.desc&limit=500"
    )
  ]);
  const submissionsById = new Map(submissions.map((submission) => [submission.id, submission]));
  const storedLogs = auditRows.map(toAccessLog).map((log) => {
    const submissionId = typeof log.details.submissionId === "string"
      ? log.details.submissionId
      : "";
    const submission = submissionsById.get(submissionId);
    if (!submission || typeof log.details.submissionTitle === "string") return log;
    return {
      ...log,
      details: {
        ...log.details,
        submissionTitle: submission.title,
        submissionKind: submission.kind,
        legacy: true
      }
    };
  });
  const logs = [
    ...storedLogs,
    ...submissions.map(toSubmissionLog)
  ]
    .sort((left, right) => Date.parse(right.created_at) - Date.parse(left.created_at))
    .slice(0, 500);
  return {
    logs,
    unreadAlerts: logs.filter((item) => item.severity !== "normal" && !item.acknowledged_at).length
  };
}

async function acknowledgeAccessAlerts() {
  const acknowledgedAt = new Date().toISOString();
  await Promise.all(["warning", "critical"].map((severity) =>
    supabase(
      `/rest/v1/release_previews?version=eq.${encodeURIComponent(AUDIT_VERSION)}&title_en=eq.${severity}&published_at=is.null`,
      {
      method: "PATCH",
      headers: supabaseHeaders("return=minimal"),
        body: JSON.stringify({ published_at: acknowledgedAt, updated_at: acknowledgedAt })
      }
    )
  ));
}

function auditDetails(value) {
  return value && typeof value === "object" ? value : {};
}

function toAccessLog(row) {
  const meta = auditDetails(row.highlights_zh);
  return {
    id: row.id,
    scope: meta.scope === "admin" ? "admin" : "public",
    event_type: row.title_zh,
    path: row.body_zh,
    method: row.body_en,
    status_code: typeof meta.status_code === "number" ? meta.status_code : null,
    ip_address: typeof meta.ip_address === "string" ? meta.ip_address : null,
    ip_source: typeof meta.ip_source === "string" ? meta.ip_source : null,
    visitor_hash: typeof meta.visitor_hash === "string" ? meta.visitor_hash : "未记录",
    country: typeof meta.country === "string" ? meta.country : null,
    region: typeof meta.region === "string" ? meta.region : null,
    city: typeof meta.city === "string" ? meta.city : null,
    user_agent: typeof meta.user_agent === "string" ? meta.user_agent : null,
    accept_language: typeof meta.accept_language === "string" ? meta.accept_language : null,
    request_id: typeof meta.request_id === "string" ? meta.request_id : null,
    forwarded_for: typeof meta.forwarded_for === "string" ? meta.forwarded_for : null,
    referrer: typeof meta.referrer === "string" ? meta.referrer : null,
    severity: row.title_en === "warning" || row.title_en === "critical"
      ? row.title_en
      : "normal",
    details: auditDetails(meta.details),
    created_at: row.created_at,
    acknowledged_at: row.published_at
  };
}

function toSubmissionLog(row) {
  const source = decodeReviewMeta(row.reviewer_note).source || {};
  return {
    id: `submission:${row.id}`,
    scope: "public",
    event_type: "submission_created",
    path: "/api/incentives/submissions",
    method: "POST",
    status_code: 201,
    ip_address: typeof source.ip_address === "string" ? source.ip_address : null,
    ip_source: typeof source.ip_source === "string" ? source.ip_source : null,
    visitor_hash: typeof source.visitor_hash === "string" ? source.visitor_hash : "未记录",
    country: typeof source.country === "string" ? source.country : null,
    region: typeof source.region === "string" ? source.region : null,
    city: typeof source.city === "string" ? source.city : null,
    user_agent: typeof source.user_agent === "string" ? source.user_agent : null,
    accept_language: typeof source.accept_language === "string" ? source.accept_language : null,
    request_id: typeof source.request_id === "string" ? source.request_id : null,
    forwarded_for: typeof source.forwarded_for === "string" ? source.forwarded_for : null,
    referrer: typeof source.referrer === "string" ? source.referrer : null,
    severity: "normal",
    details: {
      submissionId: row.id,
      kind: row.kind,
      nickname: row.nickname,
      title: row.title,
      body: row.body
    },
    created_at: row.created_at,
    acknowledged_at: null
  };
}

async function listReleasePreviews() {
  const rows = await supabase(
    "/rest/v1/release_previews?select=*&version=not.in.(__FEATURE_CONTENT_V1__,__AUDIT_LOG_V1__)&order=created_at.desc&limit=50"
  );
  const previews = rows.filter((row) => !row.version.startsWith("__"));
  if (previews.length) return previews.map(normalizeReleasePreview);
  return [await createReleasePreview(DEFAULT_RELEASE_PREVIEW)];
}

async function createReleasePreview(input) {
  const now = new Date().toISOString();
  const rows = await supabase("/rest/v1/release_previews", {
    method: "POST",
    headers: supabaseHeaders("return=representation"),
    body: JSON.stringify({
      ...input,
      published_at: input.status === "published" ? now : null
    })
  });
  return normalizeReleasePreview(rows[0]);
}

async function updateReleasePreview(id, input) {
  const rows = await supabase(
    `/rest/v1/release_previews?id=eq.${encodeURIComponent(id)}&version=not.in.(__FEATURE_CONTENT_V1__,__AUDIT_LOG_V1__)`,
    {
      method: "PATCH",
      headers: supabaseHeaders("return=representation"),
      body: JSON.stringify({
        ...input,
        updated_at: new Date().toISOString(),
        ...(input.status
          ? {
              published_at:
                input.status === "published" ? new Date().toISOString() : null
            }
          : {})
      })
    }
  );
  return normalizeReleasePreview(rows[0]);
}

async function getFeatureContentRow() {
  const rows = await supabase(
    `/rest/v1/release_previews?select=*&version=eq.${encodeURIComponent(FEATURE_CONTENT_VERSION)}&order=updated_at.desc&limit=1`
  );
  return rows[0];
}

function featureContentRowPayload(content) {
  return {
    version: FEATURE_CONTENT_VERSION,
    title_zh: "新功能页内容",
    title_en: "Updates page content",
    body_zh: "由维护者后台管理的新功能页内容。",
    body_en: "Updates page content managed in the maintainer console.",
    highlights_zh: content,
    highlights_en: [],
    target_date: null,
    status: "draft",
    published_at: null
  };
}

async function getFeatureContent() {
  const existing = await getFeatureContentRow();
  if (existing) return sanitizeFeatureContent(existing.highlights_zh);
  const content = sanitizeFeatureContent(DEFAULT_FEATURE_CONTENT);
  const rows = await supabase("/rest/v1/release_previews", {
    method: "POST",
    headers: supabaseHeaders("return=representation"),
    body: JSON.stringify(featureContentRowPayload(content))
  });
  return sanitizeFeatureContent((rows[0] && rows[0].highlights_zh) || content);
}

async function saveFeatureContent(value, preserveStoredUpdatePrompt = true) {
  const rawSections = value && typeof value === "object" && Array.isArray(value.sections) ? value.sections : [];
  if (rawSections.some((section) => !section || typeof section !== "object" || typeof section.release_version !== "string" || !section.release_version.trim())) {
    throw new Error("Every feature section requires a complete release version");
  }
  const content = sanitizeFeatureContent(value);
  if (!content.sections.length) throw new Error("At least one feature section is required");
  if (content.sections.some((section) =>
    section.visible &&
    (!section.title_zh || !section.title_en || !section.body_zh || !section.body_en)
  )) {
    throw new Error("Visible feature sections require bilingual titles and descriptions");
  }
  if (content.sections.some((section) => !isFeatureReleaseVersion(section.release_version))) {
    throw new Error("Every feature section requires a complete release version");
  }
  if (content.versions.some((version) => !isFeatureReleaseVersion(version) || version === LEGACY_FEATURE_RELEASE_VERSION)) {
    throw new Error("Feature versions must use complete release versions");
  }
  if (content.sections.some((section) =>
    section.release_version !== LEGACY_FEATURE_RELEASE_VERSION &&
    !content.versions.some((version) => version.toLowerCase() === section.release_version.toLowerCase())
  )) {
    throw new Error("Every feature section must belong to a managed feature version");
  }
  const existing = await getFeatureContentRow();
  if (preserveStoredUpdatePrompt) {
    const previous = existing ? sanitizeFeatureContent(existing.highlights_zh).sections : [];
    for (const section of content.sections) {
      if (!section.visible || previous.some(row => row.id === section.id && JSON.stringify(row) === JSON.stringify(section))) continue;
      if ([section.items_zh, section.items_en, section.items_zh_tw, section.items_ja].some(lines => new Set(lines).size < 3)) {
        throw new Error("Visible feature sections require three distinct items");
      }
    }
  }
  const contentToPersist = existing && preserveStoredUpdatePrompt
    ? { ...content, update_prompt: sanitizeFeatureContent(existing.highlights_zh).update_prompt }
    : content;
  if (!existing) {
    const rows = await supabase("/rest/v1/release_previews", {
      method: "POST",
      headers: supabaseHeaders("return=representation"),
      body: JSON.stringify(featureContentRowPayload(contentToPersist))
    });
    return sanitizeFeatureContent((rows[0] && rows[0].highlights_zh) || contentToPersist);
  }
  const rows = await supabase(
    `/rest/v1/release_previews?id=eq.${encodeURIComponent(existing.id)}`,
    {
      method: "PATCH",
      headers: supabaseHeaders("return=representation"),
      body: JSON.stringify({
        highlights_zh: contentToPersist,
        updated_at: new Date().toISOString()
      })
    }
  );
  return sanitizeFeatureContent((rows[0] && rows[0].highlights_zh) || contentToPersist);
}

async function saveAppUpdatePrompt(value) {
  const prompt = sanitizeAppUpdatePrompt(value);
  if (prompt.enabled && !/^v\d+\.\d+\.\d+$/i.test(prompt.release_version)) {
    throw new Error("Enabled update prompt requires a complete release version");
  }
  if (prompt.enabled && (!prompt.content_zh || !prompt.content_en)) {
    throw new Error("Enabled update prompt requires Chinese and English content");
  }
  const content = await getFeatureContent();
  return (await saveFeatureContent({ ...content, update_prompt: prompt }, false)).update_prompt;
}

function managedFeatureVersion(content, value) {
  const normalized = String(value || "").trim().toLowerCase();
  return content.versions.find((version) => version.toLowerCase() === normalized);
}

async function applyFeatureContentVersionOperation(operation) {
  const content = sanitizeFeatureContent(await getFeatureContent());
  if (operation && operation.type === "migrate-legacy") {
    const target = String(operation.to || "").trim();
    if (target === LEGACY_FEATURE_RELEASE_VERSION || !/^v\d+\.\d+\.\d+$/i.test(target)) {
      throw new Error("Feature versions must use complete release versions");
    }
    const legacyCount = content.sections.filter((section) => section.release_version === LEGACY_FEATURE_RELEASE_VERSION).length;
    if (!legacyCount) throw new Error("No legacy feature sections to migrate");
    const existingTarget = managedFeatureVersion(content, target);
    return saveFeatureContent({
      ...content,
      versions: existingTarget ? content.versions : [...content.versions, target],
      sections: content.sections.map((section) => section.release_version === LEGACY_FEATURE_RELEASE_VERSION
        ? { ...section, release_version: existingTarget || target }
        : section)
    });
  }
  if (operation && operation.type === "create") {
    const releaseVersion = String(operation.release_version || "").trim();
    if (!/^v\d+\.\d+\.\d+$/i.test(releaseVersion) || releaseVersion === LEGACY_FEATURE_RELEASE_VERSION) {
      throw new Error("Feature versions must use complete release versions");
    }
    if (managedFeatureVersion(content, releaseVersion)) throw new Error("Feature version already exists");
    return saveFeatureContent({ ...content, versions: [...content.versions, releaseVersion] });
  }
  if (operation && operation.type === "rename") {
    const from = managedFeatureVersion(content, operation.from);
    const to = String(operation.to || "").trim();
    if (!from) throw new Error("Feature version not found");
    if (!/^v\d+\.\d+\.\d+$/i.test(to) || to === LEGACY_FEATURE_RELEASE_VERSION) {
      throw new Error("Feature versions must use complete release versions");
    }
    const existingTarget = managedFeatureVersion(content, to);
    if (existingTarget && existingTarget !== from) throw new Error("Feature version already exists");
    return saveFeatureContent({
      ...content,
      versions: content.versions.map((version) => version === from ? to : version),
      sections: content.sections.map((section) => section.release_version.toLowerCase() === from.toLowerCase()
        ? { ...section, release_version: to }
        : section)
    });
  }
  if (!operation || operation.type !== "delete") throw new Error("Feature version operation is invalid");
  const releaseVersion = managedFeatureVersion(content, operation.release_version);
  if (!releaseVersion) throw new Error("Feature version not found");
  const sectionCount = content.sections.filter((section) => section.release_version.toLowerCase() === releaseVersion.toLowerCase()).length;
  if (sectionCount > 0 && operation.delete_sections !== true) {
    throw new Error(`Feature version contains ${sectionCount} sections`);
  }
  return saveFeatureContent({
    ...content,
    versions: content.versions.filter((version) => version !== releaseVersion),
    sections: operation.delete_sections === true
      ? content.sections.filter((section) => section.release_version.toLowerCase() !== releaseVersion.toLowerCase())
      : content.sections
  });
}

function text(form, key, max) {
  const value = form.get(key);
  return typeof value === "string" ? value.trim().slice(0, max) : "";
}

function validEmail(value) {
  return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value) && value.length <= 180;
}

class PreviewValidationError extends Error {}

// The production table still requires body_zh to contain at least one character.
// A single space satisfies that legacy constraint and normalizes back to an empty note.
const EMPTY_REQUIRED_PREVIEW_BODY = " ";

function previewFeatures(value) {
  if (!Array.isArray(value) || !value.length) {
    throw new PreviewValidationError("请至少添加一条功能项");
  }
  if (value.length > 80) throw new PreviewValidationError("功能项不能超过 80 条");
  const usedIds = new Set();
  return value.map((item, index) => {
    if (!item || typeof item !== "object") throw new PreviewValidationError("功能项格式无效");
    const id = typeof item.id === "string" ? item.id.trim().slice(0, 120) : "";
    if (!/^[A-Za-z0-9][A-Za-z0-9._:-]{0,119}$/.test(id) || id.startsWith("legacy-") || usedIds.has(id)) {
      throw new PreviewValidationError("功能项 ID 缺失或重复");
    }
    usedIds.add(id);
    const progress = item.progress === null || item.progress === undefined || item.progress === ""
      ? 0
      : item.progress;
    if (typeof progress !== "number" || !Number.isInteger(progress)) {
      throw new PreviewValidationError("功能进度必须使用指定锚点");
    }
    const rawStage = item.stage === undefined || item.stage === null || item.stage === "" ? "development" : item.stage;
    if (rawStage !== "development" && rawStage !== "testing" && rawStage !== "ready") {
      throw new PreviewValidationError("功能状态无效");
    }
    const stage = rawStage;
    if (stage === "development" && !RELEASE_PREVIEW_PROGRESS_ANCHORS.includes(progress)) {
      throw new PreviewValidationError("开发进度必须使用 0、10、30、50、65、80、90 或 95");
    }
    if (stage !== "development" && progress !== 100) {
      throw new PreviewValidationError("测试中或待上线状态必须使用完成进度");
    }
    const localizedText = (field, maxLength = 2400) => typeof item[field] === "string"
      ? item[field].trim().slice(0, maxLength)
      : "";
    const titleZh = localizedText("title_zh", 180);
    const titleEn = localizedText("title_en", 180);
    const titleZhTw = localizedText("title_zh_tw", 180);
    const titleJa = localizedText("title_ja", 180);
    const descriptionZh = Object.prototype.hasOwnProperty.call(item, "description_zh") ? localizedText("description_zh") : localizedText("content_zh");
    const descriptionEn = Object.prototype.hasOwnProperty.call(item, "description_en") ? localizedText("description_en") : localizedText("content_en");
    const descriptionZhTw = Object.prototype.hasOwnProperty.call(item, "description_zh_tw") ? localizedText("description_zh_tw") : localizedText("content_zh_tw");
    const descriptionJa = Object.prototype.hasOwnProperty.call(item, "description_ja") ? localizedText("description_ja") : localizedText("content_ja");
    if ((!titleZh && !descriptionZh) || (!titleEn && !descriptionEn)) {
      throw new PreviewValidationError("每条功能项均需填写中英文标题或描述");
    }
    if (item.display_group !== undefined && item.display_group !== "featured" && item.display_group !== "improvement" && item.display_group !== "future") {
      throw new PreviewValidationError("展示分组无效");
    }
    const displayGroup = item.display_group === "improvement" || item.display_group === "future"
      ? item.display_group
      : "featured";
    const targetVersion = displayGroup === "future" ? localizedText("target_version", 40) : "";
    if (displayGroup === "future" && !targetVersion) throw new PreviewValidationError("稍后推出的功能必须填写目标版本");
    return {
      id,
      sort_order: index + 1,
      progress,
      stage,
      display_group: displayGroup,
      target_version: targetVersion,
      title_zh: titleZh,
      title_en: titleEn,
      title_zh_tw: titleZhTw,
      title_ja: titleJa,
      description_zh: descriptionZh,
      description_en: descriptionEn,
      description_zh_tw: descriptionZhTw,
      description_ja: descriptionJa,
      content_zh: legacyPreviewContent(titleZh, descriptionZh),
      content_en: legacyPreviewContent(titleEn, descriptionEn),
      content_zh_tw: legacyPreviewContent(titleZhTw, descriptionZhTw),
      content_ja: legacyPreviewContent(titleJa, descriptionJa)
    };
  });
}

function previewPayload(body) {
  const hasOwn = (field) => Object.prototype.hasOwnProperty.call(body, field);
  const status = body.status === "published" ? "published" : "draft";
  const version = typeof body.version === "string" ? body.version.trim().slice(0, 40) : "";
  if (version.startsWith("__")) throw new PreviewValidationError("Invalid version");
  const structured = Array.isArray(body.features) || ["note_zh", "note_en", "note_zh_tw", "note_ja"].some(hasOwn);
  const sourceField = (noteField, legacyField) => structured && hasOwn(noteField) ? noteField : legacyField;
  const bodyZhField = sourceField("note_zh", "body_zh");
  const bodyEnField = sourceField("note_en", "body_en");
  const bodyZh = typeof body[bodyZhField] === "string" ? body[bodyZhField].trim().slice(0, 2400) : "";
  const bodyEn = typeof body[bodyEnField] === "string" ? body[bodyEnField].trim().slice(0, 2400) : "";
  const optionalLocalizedBody = (noteField, legacyField) => hasOwn(sourceField(noteField, legacyField))
    ? {
        [legacyField]: typeof body[sourceField(noteField, legacyField)] === "string"
          ? body[sourceField(noteField, legacyField)].trim().slice(0, 2400)
          : ""
      }
    : {};
  const features = structured ? previewFeatures(body.features) : null;
  return {
    version,
    title_zh: version,
    title_en: version,
    title_zh_tw: version,
    title_ja: version,
    body_zh: bodyZh || EMPTY_REQUIRED_PREVIEW_BODY,
    body_en: bodyEn,
    highlights_zh: features
      ? [{ schema_version: RELEASE_PREVIEW_SCHEMA_VERSION, features }, ...features.map((feature) => feature.content_zh)]
      : [],
    highlights_en: features ? features.map((feature) => feature.content_en) : [],
    ...(features ? {
      highlights_zh_tw: features.map((feature) => feature.content_zh_tw),
      highlights_ja: features.map((feature) => feature.content_ja)
    } : {}),
    ...optionalLocalizedBody("note_zh_tw", "body_zh_tw"),
    ...optionalLocalizedBody("note_ja", "body_ja"),
    target_date:
      typeof body.target_date === "string" && /^\d{4}-\d{2}-\d{2}$/.test(body.target_date)
        ? body.target_date
        : null,
    status
  };
}

function hasStructuredPreviewInput(body) {
  const hasOwn = (field) => Object.prototype.hasOwnProperty.call(body, field);
  return Array.isArray(body.features) || ["note_zh", "note_en", "note_zh_tw", "note_ja"].some(hasOwn);
}

async function handlePublic(request) {
  try {
    const token = readCookie(request, VOTER_COOKIE);
    const data = await getPublicIncentives(
      token ? await sha256(token) : undefined,
      parsePublicPreviewPageOptions(request)
    );
    return json({ ...data, configured: true });
  } catch (error) {
    if (error instanceof Error && error.message === "Invalid preview cursor") {
      return jsonError(error.message, 400);
    }
    if (error instanceof Error && error.message.includes("not configured")) {
      return json({ suggestions: [], previews: [], next_preview_cursor: null, configured: false });
    }
    return jsonError("Unable to load community updates", 500);
  }
}

async function handleFeatures() {
  try {
    return json({ content: publicFeatureContent(await getFeatureContent()) });
  } catch {
    return jsonError("Unable to load feature content", 500);
  }
}

async function handleAppUpdate() {
  try {
    return json({ update: (await getFeatureContent()).update_prompt });
  } catch {
    return jsonError("Unable to load app update information", 500);
  }
}

async function handleSubmission(request) {
  if (!isSameOrigin(request)) return jsonError("Invalid origin", 403);
  try {
    const form = await request.formData();
    if (text(form, "company", 200)) return jsonError("Invalid submission");

    const kind = text(form, "kind", 20);
    const nickname = text(form, "nickname", 48);
    const email = text(form, "email", 180).toLowerCase();
    const title = text(form, "title", 120);
    const body = text(form, "body", 4000);
    if (kind !== "feature" && kind !== "bug") return jsonError("Invalid submission type");
    if (!nickname) return jsonError("Nickname is required");
    if (!validEmail(email)) return jsonError("A valid email is required");
    if (title.length < 4) return jsonError("Please add a more specific title");
    if (body.length < 12) return jsonError("Please add a little more detail");

    const files = form
      .getAll("attachments")
      .filter((value) => typeof File !== "undefined" && value instanceof File && value.size > 0);
    if (files.length > MAX_FILES) return jsonError("Up to 3 attachments are allowed");
    if (files.some((file) => !ALLOWED_MIME_TYPES.has(file.type))) {
      return jsonError("Only JPEG, PNG, WebP, GIF, MP4, WebM or MOV attachments are allowed");
    }
    if (files.some((file) => file.size > MAX_FILE_SIZE)) {
      return jsonError("Each attachment must be 15 MB or smaller");
    }
    if (files.reduce((total, file) => total + file.size, 0) > MAX_TOTAL_SIZE) {
      return jsonError("Attachments must total 30 MB or less");
    }

    const id = crypto.randomUUID();
    const attachments = await uploadAttachments(files, id);
    const submission = await createSubmission({
      id,
      kind,
      nickname,
      email,
      title,
      body,
      attachments,
      source: await safeAccessEventSource(request)
    });
    return json({ id: submission.id, status: submission.status }, 201);
  } catch (error) {
    if (error instanceof Error && error.message.includes("not configured")) {
      return jsonError("Submission service is not configured yet", 503);
    }
    return jsonError("Submission could not be saved. Please try again later.", 500);
  }
}

async function handleLike(request) {
  if (!isSameOrigin(request)) return jsonError("Invalid origin", 403);
  try {
    const body = await request.json();
    const submissionId = typeof body.submissionId === "string" ? body.submissionId : "";
    if (!/^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i.test(submissionId)) {
      return jsonError("Invalid suggestion");
    }
    const existingToken = readCookie(request, VOTER_COOKIE);
    const token = existingToken || crypto.randomUUID();
    const result = await toggleSuggestionLike(submissionId, await sha256(token));
    return json(
      result,
      200,
      existingToken ? {} : { "Set-Cookie": voterCookie(token) }
    );
  } catch (error) {
    if (error instanceof Error && error.message.includes("not configured")) {
      return jsonError("Like service is not configured yet", 503);
    }
    return jsonError("Like could not be saved", 500);
  }
}

async function handleLogin(request) {
  if (!isSameOrigin(request)) {
    await safeRecordAccessEvent(request, { scope: "admin", eventType: "cross_origin_login_attempt", severity: "critical", statusCode: 403 });
    return jsonError("Invalid origin", 403);
  }
  try {
    const body = await request.json();
    const password = typeof body.password === "string" ? body.password : "";
    if (!(await verifyAdminPassword(password))) {
      await safeRecordAccessEvent(request, { scope: "admin", eventType: "login_failed", severity: "warning", statusCode: 401 });
      return jsonError("密码不正确", 401);
    }
    await safeRecordAccessEvent(request, { scope: "admin", eventType: "login_succeeded", statusCode: 200 });
    return json(
      { ok: true },
      200,
      { "Set-Cookie": adminCookie(await createAdminSession()) }
    );
  } catch (error) {
    const unconfigured = error instanceof Error && error.message.includes("not configured");
    return jsonError(unconfigured ? "后台登录尚未配置" : "登录失败", unconfigured ? 503 : 500);
  }
}

function handleLogout(request) {
  if (!isSameOrigin(request)) return jsonError("Invalid origin", 403);
  return json({ ok: true }, 200, { "Set-Cookie": clearAdminCookie() });
}

const AUDITED_SUBMISSION_FIELDS = [
  "kind",
  "nickname",
  "email",
  "title",
  "body",
  "status",
  "reward_status",
  "developer_reply",
  "is_flagged",
  "is_public",
  "like_count",
  "created_at"
];

function changedSubmissionFields(previous, submission) {
  return AUDITED_SUBMISSION_FIELDS
    .filter((field) => previous[field] !== submission[field])
    .map((field) => ({
      field,
      before: previous[field] == null ? null : previous[field],
      after: submission[field] == null ? null : submission[field]
    }));
}

async function handleAdminSubmissions(request) {
  if (!(await isAdminRequest(request))) {
    if (request.method !== "GET") {
      await safeRecordAccessEvent(request, {
        scope: "admin",
        eventType: request.method === "DELETE" ? "unauthorized_submission_delete" : "unauthorized_submission_update",
        severity: isSameOrigin(request) ? "warning" : "critical",
        statusCode: 401
      });
    }
    return jsonError("Unauthorized", 401);
  }
  if (request.method === "GET") {
    try {
      return json({ submissions: await listSubmissions() });
    } catch {
      return jsonError("无法读取提交记录", 500);
    }
  }
  if (request.method === "DELETE") {
    if (!isSameOrigin(request)) {
      await safeRecordAccessEvent(request, { scope: "admin", eventType: "unauthorized_submission_delete", severity: "critical", statusCode: 401 });
      return jsonError("Unauthorized", 401);
    }
    try {
      const body = await request.json();
      const id = typeof body.id === "string" ? body.id : "";
      if (!id) return jsonError("Invalid deletion");
      const deleted = await deleteSubmission(id);
      await safeRecordAccessEvent(request, {
        scope: "admin",
        eventType: "submission_deleted",
        statusCode: 200,
        details: {
          submissionId: id,
          submissionTitle: deleted.title,
          submissionKind: deleted.kind,
          snapshot: {
            title: deleted.title,
            body: deleted.body,
            nickname: deleted.nickname,
            status: deleted.status,
            reward_status: deleted.reward_status,
            developer_reply: deleted.developer_reply,
            like_count: deleted.like_count
          }
        }
      });
      return json({ ok: true });
    } catch {
      return jsonError("删除失败", 500);
    }
  }
  if (request.method !== "PATCH") return jsonError("Method not allowed", 405);
  if (!isSameOrigin(request)) {
    await safeRecordAccessEvent(request, {
      scope: "admin",
      eventType: "unauthorized_submission_update",
      severity: "critical",
      statusCode: 401
    });
    return jsonError("Unauthorized", 401);
  }
  try {
    const body = await request.json();
    const statuses = ["pending", "reviewing", "accepted", "declined"];
    const rewards = ["not_eligible", "pending", "issued"];
    const id = typeof body.id === "string" ? body.id : "";
    const kind = body.kind === "feature" || body.kind === "bug" ? body.kind : undefined;
    const nickname = typeof body.nickname === "string" ? body.nickname.trim().slice(0, 48) : undefined;
    const email = typeof body.email === "string" ? body.email.trim().toLowerCase().slice(0, 180) : undefined;
    const title = typeof body.title === "string" ? body.title.trim().slice(0, 120) : undefined;
    const content = typeof body.body === "string" ? body.body.trim().slice(0, 4000) : undefined;
    const status = statuses.includes(body.status) ? body.status : undefined;
    const reward = rewards.includes(body.reward_status) ? body.reward_status : undefined;
    const reply =
      typeof body.developer_reply === "string"
        ? body.developer_reply.trim().slice(0, 2000)
        : undefined;
    const isFlagged = typeof body.is_flagged === "boolean" ? body.is_flagged : undefined;
    const isPublic = typeof body.is_public === "boolean" ? body.is_public : undefined;
    const likeCount = typeof body.like_count === "number" && Number.isInteger(body.like_count) && body.like_count >= 0
      ? body.like_count
      : undefined;
    const createdAt = typeof body.created_at === "string" && !Number.isNaN(Date.parse(body.created_at))
      ? new Date(body.created_at).toISOString()
      : undefined;
    if (!id || (nickname !== undefined && !nickname) || (title !== undefined && title.length < 4) ||
      (content !== undefined && content.length < 12) || (email !== undefined && !validEmail(email)) ||
      (body.like_count !== undefined && likeCount === undefined) || (body.created_at !== undefined && createdAt === undefined) ||
      (!kind && nickname === undefined && email === undefined && title === undefined && content === undefined && !status && !reward && reply === undefined && isFlagged === undefined && isPublic === undefined && likeCount === undefined && createdAt === undefined)) {
      return jsonError("Invalid update");
    }
    const { submission, previous } = await updateSubmission(id, {
      ...(kind ? { kind } : {}),
      ...(nickname !== undefined ? { nickname } : {}),
      ...(email !== undefined ? { email } : {}),
      ...(title !== undefined ? { title } : {}),
      ...(content !== undefined ? { body: content } : {}),
      ...(status ? { status } : {}),
      ...(reward ? { reward_status: reward } : {}),
      ...(reply !== undefined ? { developer_reply: reply || null } : {}),
      ...(isFlagged !== undefined ? { is_flagged: isFlagged } : {}),
      ...(isPublic !== undefined ? { is_public: status && status !== "accepted" ? false : isPublic } : {}),
      ...(likeCount !== undefined ? { like_count: likeCount } : {}),
      ...(createdAt !== undefined ? { created_at: createdAt } : {})
    });
    await safeRecordAccessEvent(request, {
      scope: "admin",
      eventType: "submission_updated",
      statusCode: 200,
      details: {
        submissionId: id,
        submissionTitle: submission.title,
        submissionKind: submission.kind,
        changes: changedSubmissionFields(previous, submission)
      }
    });
    return json({ submission });
  } catch {
    return jsonError("更新失败", 500);
  }
}

function cleanClientDetails(value) {
  const source = value && typeof value === "object" ? value : {};
  const text = (key, max) =>
    typeof source[key] === "string" ? source[key].slice(0, max) : null;
  const number = (key) =>
    typeof source[key] === "number" && Number.isFinite(source[key]) ? source[key] : null;
  const connection = source.connection && typeof source.connection === "object"
    ? source.connection
    : {};
  return {
    page_title: text("page_title", 200),
    page_url: text("page_url", 1200),
    timezone: text("timezone", 80),
    language: text("language", 50),
    languages: Array.isArray(source.languages)
      ? source.languages.filter((item) => typeof item === "string").slice(0, 12).map((item) => item.slice(0, 50))
      : [],
    platform: text("platform", 120),
    mobile: typeof source.mobile === "boolean" ? source.mobile : null,
    viewport: text("viewport", 30),
    screen: text("screen", 30),
    pixel_ratio: number("pixel_ratio"),
    color_depth: number("color_depth"),
    touch_points: number("touch_points"),
    hardware_concurrency: number("hardware_concurrency"),
    device_memory_gb: number("device_memory_gb"),
    cookies_enabled: typeof source.cookies_enabled === "boolean" ? source.cookies_enabled : null,
    do_not_track: text("do_not_track", 20),
    connection: {
      effective_type: typeof connection.effective_type === "string" ? connection.effective_type.slice(0, 30) : null,
      downlink_mbps: typeof connection.downlink_mbps === "number" && Number.isFinite(connection.downlink_mbps) ? connection.downlink_mbps : null,
      rtt_ms: typeof connection.rtt_ms === "number" && Number.isFinite(connection.rtt_ms) ? connection.rtt_ms : null,
      save_data: typeof connection.save_data === "boolean" ? connection.save_data : null
    },
    navigation_type: text("navigation_type", 30)
  };
}

async function handleAccess(request) {
  if (!isSameOrigin(request)) return new Response(null, { status: 403 });
  try {
    const body = await request.json();
    const path = typeof body.path === "string" ? body.path : "/";
    const details = cleanClientDetails(body.details);
    const pathname = new URL(path, request.url).pathname;
    const scope = pathname === "/admin" || pathname.startsWith("/admin/") ? "admin" : "public";
    await safeRecordAccessEvent(request, {
      scope,
      eventType: "page_view",
      path,
      method: "GET",
      statusCode: 200,
      referrer: typeof body.referrer === "string" ? body.referrer : undefined,
      details: {
        ...details,
        ...(scope === "admin" ? { authenticated: await isAdminRequest(request) } : {})
      }
    });
  } catch {
    // A failed audit write is intentionally invisible to the page visitor.
  }
  return new Response(null, { status: 204 });
}

async function handleAdminAccessLogs(request) {
  if (!(await isAdminRequest(request))) return jsonError("Unauthorized", 401);
  if (request.method === "GET") {
    try {
      return json(await listAccessLogs());
    } catch {
      return jsonError("无法读取访问日志", 500);
    }
  }
  if (request.method === "PATCH" && isSameOrigin(request)) {
    try {
      await acknowledgeAccessAlerts();
      await safeRecordAccessEvent(request, { scope: "admin", eventType: "security_alerts_acknowledged", statusCode: 200 });
      return json({ ok: true });
    } catch {
      return jsonError("操作失败", 500);
    }
  }
  await safeRecordAccessEvent(request, {
    scope: "admin",
    eventType: "unauthorized_alert_acknowledge",
    severity: isSameOrigin(request) ? "warning" : "critical",
    statusCode: 401
  });
  return jsonError("Unauthorized", 401);
}

function cleanTranslationEntries(value) {
  if (!Array.isArray(value)) return [];
  const entries = value
    .filter((item) => item && typeof item === "object")
    .map((item) => ({
      key: typeof item.key === "string" ? item.key.trim().slice(0, 120) : "",
      text: typeof item.text === "string" ? item.text.trim().slice(0, 2400) : ""
    }))
    .filter((item) => item.key && item.text);
  if (entries.length > 80) throw new Error("翻译内容不能超过 80 项");
  const usedKeys = new Set();
  for (const entry of entries) {
    if (usedKeys.has(entry.key)) throw new Error(`翻译键重复：${entry.key}`);
    usedKeys.add(entry.key);
  }
  return entries;
}

function cleanTranslationTargets(value) {
  if (!Array.isArray(value)) return [];
  const usedLocales = new Set();
  return value
    .filter((item) => typeof item === "string")
    .map((item) => item.trim().toLowerCase().slice(0, 16))
    .filter((item) => /^[a-z]{2,3}(?:-[a-z0-9]{2,8})?$/.test(item) && !usedLocales.has(item) && (usedLocales.add(item), true))
    .slice(0, 8);
}

function parseTranslations(value, targets, entries) {
  const source = value && typeof value === "object" ? value : {};
  const translations = source.translations && typeof source.translations === "object"
    ? source.translations
    : source;
  const extraLocales = Object.keys(translations).filter((locale) => !targets.includes(locale));
  if (extraLocales.length) throw new Error(`Translation response contains unexpected locale ${extraLocales[0]}`);
  const result = {};
  const expectedKeys = new Set(entries.map((entry) => entry.key));
  for (const locale of targets) {
    const language = translations[locale];
    if (!language || typeof language !== "object") throw new Error(`Translation response is missing ${locale}`);
    const extraKeys = Object.keys(language).filter((key) => !expectedKeys.has(key));
    if (extraKeys.length) throw new Error(`Translation response contains unexpected key ${locale}.${extraKeys[0]}`);
    result[locale] = {};
    for (const entry of entries) {
      const translated = language[entry.key];
      if (typeof translated !== "string" || !translated.trim()) {
        throw new Error(`Translation response is missing ${locale}.${entry.key}`);
      }
      result[locale][entry.key] = translated.trim().slice(0, 2400);
    }
  }
  return result;
}

async function translateChineseContent(input) {
  const entries = cleanTranslationEntries(input.entries);
  const targetLocales = cleanTranslationTargets(input.targetLocales);
  if (!entries.length) throw new Error("请先填写中文内容");
  if (!targetLocales.length) throw new Error("请至少选择一种目标语言");
  if (!CONFIG.deepseekApiKey) throw new Error("DEEPSEEK_API_KEY is not configured");

  const response = await fetch(`${(CONFIG.deepseekBaseUrl || "https://api.deepseek.com").replace(/\/$/, "")}/chat/completions`, {
    method: "POST",
    headers: {
      Authorization: `Bearer ${CONFIG.deepseekApiKey}`,
      "Content-Type": "application/json"
    },
    body: JSON.stringify({
      model: CONFIG.deepseekModel || "deepseek-v4-flash",
      messages: [
        {
          role: "system",
          content: "You are a localization translator for a software product. Translate Chinese source strings into every requested target locale. Preserve line breaks, list structure, markdown, URLs, code, version numbers, product names, and placeholders exactly when appropriate. Do not add commentary. Return only JSON in this exact shape: {\"translations\": {\"<locale>\": {\"<key>\": \"translated text\"}}}. Every requested locale must contain every input key."
        },
        {
          role: "user",
          content: JSON.stringify({ source_locale: "zh-CN", target_locales: targetLocales, entries })
        }
      ],
      response_format: { type: "json_object" },
      temperature: 0.2,
      max_tokens: 8192,
      stream: false,
      thinking: { type: "disabled" }
    })
  });
  if (!response.ok) throw new Error(`翻译服务暂时不可用（HTTP ${response.status}）`);
  const data = await response.json();
  const content = data && data.choices && data.choices[0] && data.choices[0].message
    ? data.choices[0].message.content
    : "";
  if (!content) throw new Error("翻译服务未返回内容");
  try {
    return { translations: parseTranslations(JSON.parse(content), targetLocales, entries) };
  } catch (error) {
    if (error instanceof Error && error.message.startsWith("Translation response")) throw error;
    throw new Error("翻译结果格式异常，请重试");
  }
}

async function handleAdminTranslation(request) {
  if (!isSameOrigin(request) || !(await isAdminRequest(request))) return jsonError("Unauthorized", 401);
  if (request.method !== "POST") return jsonError("Method not allowed", 405);
  try {
    return json(await translateChineseContent(await request.json()));
  } catch (error) {
    const message = error instanceof Error ? error.message : "翻译失败";
    return jsonError(message, message.includes("not configured") ? 503 : 400);
  }
}

// A probe never accepts a target ID or content from the caller.
async function probeDraftStorage() {
  const version = "probe-" + crypto.randomUUID().replaceAll("-", "");
  const payload = previewPayload({ version, status: "draft", body_zh: "probe", body_en: "probe" });
  const draft = await createReleasePreview(payload);
  const path = "/rest/v1/release_previews?id=eq." + encodeURIComponent(draft.id)
    + "&version=eq." + version + "&status=eq.draft";
  try {
    await updateReleasePreview(draft.id, { body_zh: "verified", status: "draft" });
    const row = (await listReleasePreviews()).find(item => item.id === draft.id);
    if (row?.status !== "draft" || row.version !== version || row.body_zh !== "verified") {
      throw new Error("Draft readback failed");
    }
  } finally {
    const removed = await supabase(path, { method: "DELETE", headers: supabaseHeaders("return=representation") });
    if (removed?.length !== 1 || removed[0].id !== draft.id) throw new Error("Probe cleanup failed");
  }
  const rows = await listReleasePreviews();
  if (rows.some(item => item.id === draft.id)) throw new Error("Probe still present");
  return json({ created: true, updated: true, readBack: true, cleaned: true });
}

async function handleAdminPreviews(request) {
  if (!(await authorizeContent(request, CONFIG.contentDigest, isAdminRequest, isSameOrigin))) return jsonError("Unauthorized", 401);
  if (request.method === "GET") {
    try {
      const records = await listReleasePreviews();
      return json({
        previews: records.filter((preview) => preview.status === "published"),
        drafts: records.filter((preview) => preview.status === "draft")
      });
    } catch {
      return jsonError("无法读取版本预告", 500);
    }
  }
  if (request.method === "POST") {
    try {
      if (request.headers.has("authorization") && request.headers.get("x-content-probe") === "draft") {
        return await probeDraftStorage();
      }
      const payload = previewPayload(await request.json());
      if (!payload.version) {
        return jsonError("版本号为必填项");
      }
      return json({ preview: await createReleasePreview(payload) }, 201);
    } catch (error) {
      if (error instanceof PreviewValidationError) return jsonError(error.message);
      return jsonError("发布失败", 500);
    }
  }
  if (request.method === "PATCH") {
    try {
      const body = await request.json();
      const id = typeof body.id === "string" ? body.id : "";
      if (!id || (body.status !== "draft" && body.status !== "published")) {
        return jsonError("Invalid update");
      }
      const hasContent = [
        "version", "body_zh", "body_en", "body_zh_tw", "body_ja",
        "note_zh", "note_en", "note_zh_tw", "note_ja", "features", "target_date"
      ]
        .some((field) => Object.prototype.hasOwnProperty.call(body, field));
      if (hasContent && !hasStructuredPreviewInput(body)) {
        const existing = (await listReleasePreviews()).find((preview) => preview.id === id);
        if (existing?.features.some((feature) => !feature.id.startsWith("legacy-"))) {
          return jsonError("该预告已使用结构化功能项，请刷新维护者后台后再编辑", 409);
        }
      }
      const payload = hasContent ? previewPayload(body) : { status: body.status };
      if (hasContent && !payload.version) {
        return jsonError("版本号为必填项");
      }
      return json({
        preview: await updateReleasePreview(id, payload)
      });
    } catch (error) {
      if (error instanceof PreviewValidationError) return jsonError(error.message);
      return jsonError("更新失败", 500);
    }
  }
  return jsonError("Method not allowed", 405);
}

async function handleAdminFeatures(request) {
  if (!(await authorizeContent(request, CONFIG.contentDigest, isAdminRequest, isSameOrigin))) return jsonError("Unauthorized", 401);
  if (request.method === "GET") {
    try {
      return json({ content: await getFeatureContent() });
    } catch {
      return jsonError("无法读取新功能页内容", 500);
    }
  }
  if (request.method === "PUT") {
    try {
      const body = await request.json();
      return json({ content: body.operation
        ? await applyFeatureContentVersionOperation(body.operation)
        : await saveFeatureContent(body.content) });
    } catch (error) {
      if (error instanceof Error && error.message.includes("three distinct items")) {
        return jsonError("每个公开功能大点在各语言下至少需要 3 条不同的非空分条", 400);
      }
      const message = error instanceof Error && error.message.includes("At least one")
        ? "至少保留一条新功能内容"
        : error instanceof Error && error.message.includes("bilingual")
          ? "前台显示的条目必须补全中英文标题和描述"
          : error instanceof Error && error.message.includes("contains")
            ? `该版本仍有功能条目，请确认是否连同 ${(error.message.match(/\d+/) || [])[0] || "全部"} 条功能一起删除`
            : error instanceof Error && error.message.includes("already exists")
              ? "该版本号已存在"
              : error instanceof Error && error.message.includes("not found")
                ? "找不到要操作的版本"
                : error instanceof Error && error.message.includes("No legacy")
                  ? "当前没有可迁移的早期更新条目"
                  : error instanceof Error && error.message.includes("release version")
                    ? "每条新功能必须填写完整版本号（例如 v2.1.8）"
                    : "保存失败";
      return jsonError(message, 400);
    }
  }
  return jsonError("Unauthorized", 401);
}

async function handleAdminAppUpdate(request) {
  if (!(await authorizeContent(request, CONFIG.contentDigest, isAdminRequest, isSameOrigin))) return jsonError("Unauthorized", 401);
  if (request.method === "GET") {
    try {
      return json({ update: (await getFeatureContent()).update_prompt });
    } catch {
      return jsonError("无法读取更新弹窗设置", 500);
    }
  }
  if (request.method === "PUT") {
    try {
      const body = await request.json();
      return json({ update: await saveAppUpdatePrompt(body.update) });
    } catch (error) {
      const message = error instanceof Error && error.message.includes("release version")
        ? "启用弹窗前请填写完整版本号（例如 v3.4.1）"
        : error instanceof Error && error.message.includes("Chinese and English")
          ? "启用弹窗前请补全简体中文和英文更新内容"
          : "保存失败";
      return jsonError(message, 400);
    }
  }
  return jsonError("Unauthorized", 401);
}

// ---------------------------------------------------------------------------
// Promo Code helpers
// ---------------------------------------------------------------------------

function maskPromoCode(code) {
  if (code.length <= 8) return code;
  return code.slice(0, 5) + code.slice(5, -3).replace(/./g, "*") + code.slice(-3);
}

function escapeCsvField(value) {
  if (value.includes(",") || value.includes('"') || value.includes("\n") || value.includes("\r")) {
    return `"${value.replace(/"/g, '""')}"`;
  }
  return value;
}

async function supabaseRaw(path, init = {}) {
  requireSupabase();
  return fetch(`${normalizedSupabaseUrl()}${path}`, {
    ...init,
    headers: { ...supabaseHeaders(), ...(init.headers || {}) }
  });
}

async function supabaseRpc(fnName, params) {
  return supabase(`/rest/v1/rpc/${fnName}`, {
    method: "POST",
    body: JSON.stringify(params)
  });
}

// Whitelists must match the SSR route handler (app/api/incentives/admin/promo-codes/route.ts).
const PROMO_CODE_VALID_STATUSES = ["available", "assigned", "revoked", "expired", "all"];
const PROMO_CODE_VALID_DATE_FIELDS = ["imported_at", "assigned_at", "microsoft_expire_at"];

function buildPromoCodeFilters(url) {
  const sp = url.searchParams;
  const page = Math.max(1, Number(sp.get("page")) || 1);
  const pageSize = Math.min(200, Math.max(1, Number(sp.get("pageSize")) || 20));
  const statusParam = sp.get("status");
  const status = statusParam && PROMO_CODE_VALID_STATUSES.includes(statusParam) ? statusParam : undefined;
  const orderId = sp.get("orderId") || undefined;
  const channel = sp.get("channel") || undefined;
  const search = sp.get("search") || undefined;
  const dateFrom = sp.get("dateFrom") || undefined;
  const dateTo = sp.get("dateTo") || undefined;
  const dateFieldParam = sp.get("dateField");
  const dateField = dateFieldParam && PROMO_CODE_VALID_DATE_FIELDS.includes(dateFieldParam) ? dateFieldParam : undefined;
  return { page, pageSize, status, orderId, channel, search, dateFrom, dateTo, dateField };
}

function applyPromoCodeFilters(params, filters) {
  const { status, orderId, channel, search, dateFrom, dateTo, dateField } = filters;
  if (status && status !== "all") params.set("distribution_status", `eq.${status}`);
  if (orderId) params.set("order_id", `eq.${orderId}`);
  if (channel) params.set("assigned_channel", `eq.${channel}`);
  if (search && search.trim()) {
    const term = search.trim();
    const cols = ["code", "microsoft_code_id", "assigned_to_name", "assigned_to_email", "campaign", "raw_order_id", "note"];
    params.set("or", `(${cols.map((c) => `${c}.ilike.*${term}*`).join(",")})`);
  }
  if (dateFrom && dateTo && dateField) {
    params.set("and", `(${dateField}.gte.${dateFrom},${dateField}.lte.${dateTo})`);
  } else if (dateFrom && dateField) {
    params.set(dateField, `gte.${dateFrom}`);
  } else if (dateTo && dateField) {
    params.set(dateField, `lte.${dateTo}`);
  }
}

// ---------------------------------------------------------------------------
// Promo Code handlers
// ---------------------------------------------------------------------------

async function handleAdminPromoCodes(request) {
  if (!(await isAdminRequest(request))) return jsonError("Unauthorized", 401);

  if (request.method === "GET") {
    try {
      const url = new URL(request.url);
      const filters = buildPromoCodeFilters(url);
      const { page, pageSize } = filters;

      const params = new URLSearchParams({
        select: "*",
        order: "created_at.desc",
        limit: String(pageSize),
        offset: String((page - 1) * pageSize)
      });
      applyPromoCodeFilters(params, filters);

      const raw = await supabaseRaw(`/rest/v1/promo_codes?${params}`, {
        headers: { Prefer: "count=exact" }
      });
      if (!raw.ok) {
        const detail = await raw.text();
        // PostgREST reports a missing table as 404 + PGRST205; surface it as an
        // explicit "table not initialized" 503 instead of a generic 500.
        if (raw.status === 404 && detail.includes("PGRST205")) {
          return json({ error: "promo_codes table not initialized", code: "TABLE_NOT_INITIALIZED" }, 503);
        }
        throw new Error(`List failed (${raw.status}): ${detail.slice(0, 200)}`);
      }
      const codes = await raw.json();
      let total = 0;
      const cr = raw.headers.get("content-range");
      if (cr) {
        const m = cr.match(/\/(\d+|\*)/);
        if (m && m[1] !== "*") total = Number(m[1]);
      }

      let stats;
      try {
        stats = await supabaseRpc("promo_code_dashboard_stats", {});
        if (Array.isArray(stats)) stats = stats[0];
      } catch { stats = null; }

      // Metadata-only order list for the filter dropdown; the selected columns
      // never contain redeem codes. Tolerate a missing table.
      let orders = [];
      try {
        const orderRows = await supabase(
          "/rest/v1/promo_code_orders?select=id,microsoft_order_id,order_name,product_name,product_id,source,code_count,imported_at,microsoft_synced_at,created_at,updated_at&order=order_name.asc"
        );
        if (Array.isArray(orderRows)) orders = orderRows;
      } catch { orders = []; }

      return json({ codes, total, page, pageSize, stats, orders });
    } catch (e) {
      console.error("Promo code list error:", e);
      return jsonError("Internal server error", 500);
    }
  }

  if (request.method === "POST") {
    if (!isSameOrigin(request)) return jsonError("Cross-origin request rejected", 403);
    try {
      const body = await request.json();
      const result = await supabaseRpc("bulk_import_promo_codes", {
        p_rows: body.rows,
        p_order_info: body.orderInfo || {}
      });
      return json(result);
    } catch (e) {
      console.error("Promo code import error:", e);
      return jsonError("Internal server error", 500);
    }
  }

  if (request.method === "PATCH") {
    if (!isSameOrigin(request)) return jsonError("Cross-origin request rejected", 403);
    try {
      const body = await request.json();

      // Batch update mode
      if (body.ids && Array.isArray(body.ids)) {
        const ALLOWED_BATCH_FIELDS = new Set(["note", "campaign", "assigned_channel"]);
        const sanitized = {};
        for (const [key, value] of Object.entries(body.changes || {})) {
          if (ALLOWED_BATCH_FIELDS.has(key)) sanitized[key] = value;
        }
        if (Object.keys(sanitized).length === 0) return jsonError("没有可修改的字段", 400);

        let updated = 0;
        for (const id of body.ids) {
          const existing = await supabase(
            `/rest/v1/promo_codes?select=*&id=eq.${encodeURIComponent(id)}&limit=1`
          );
          if (!existing || existing.length === 0) continue;
          const oldData = existing[0];

          const rows = await supabase(
            `/rest/v1/promo_codes?id=eq.${encodeURIComponent(id)}`,
            {
              method: "PATCH",
              headers: { Prefer: "return=representation" },
              body: JSON.stringify({ ...sanitized, updated_at: new Date().toISOString() })
            }
          );
          if (rows && rows.length > 0) {
            updated++;
            await supabase("/rest/v1/promo_code_logs", {
              method: "POST",
              headers: supabaseHeaders("return=minimal"),
              body: JSON.stringify({
                promo_code_id: id,
                action: "EDIT",
                previous_data: oldData,
                new_data: sanitized,
                metadata: { changed_fields: Object.keys(sanitized) }
              })
            });
          }
        }
        return json({ updated });
      }

      // Single update mode
      const { id, changes } = body;
      if (!id) return jsonError("缺少 id", 400);

      // Whitelist editable metadata columns; never pass client-supplied changes
      // through raw (would allow overwriting distribution_status, code, etc.).
      const ALLOWED_SINGLE_FIELDS = new Set([
        "assigned_at", "assigned_to_name", "assigned_to_email", "assigned_channel", "note", "campaign"
      ]);
      const sanitized = {};
      for (const [key, value] of Object.entries(changes || {})) {
        if (ALLOWED_SINGLE_FIELDS.has(key)) sanitized[key] = value;
      }
      if (Object.keys(sanitized).length === 0) return jsonError("没有可修改的字段", 400);

      // Fetch old data for audit log
      const existing = await supabase(
        `/rest/v1/promo_codes?select=*&id=eq.${encodeURIComponent(id)}&limit=1`
      );
      if (!existing || existing.length === 0) return jsonError("未找到该兑换码", 404);
      const oldData = existing[0];

      const rows = await supabase(
        `/rest/v1/promo_codes?id=eq.${encodeURIComponent(id)}`,
        {
          method: "PATCH",
          headers: { Prefer: "return=representation" },
          body: JSON.stringify({ ...sanitized, updated_at: new Date().toISOString() })
        }
      );
      if (!rows || rows.length === 0) return jsonError("未找到该兑换码", 404);

      // Insert audit log
      await supabase("/rest/v1/promo_code_logs", {
        method: "POST",
        headers: supabaseHeaders("return=minimal"),
        body: JSON.stringify({
          promo_code_id: id,
          action: "EDIT",
          previous_data: oldData,
          new_data: sanitized,
          metadata: { changed_fields: Object.keys(sanitized) }
        })
      });

      return json(rows[0]);
    } catch (e) {
      console.error("Promo code update error:", e);
      return jsonError("Internal server error", 500);
    }
  }

  if (request.method === "DELETE") {
    if (!isSameOrigin(request)) return jsonError("Cross-origin request rejected", 403);
    try {
      const body = await request.json();
      const { id } = body;
      if (!id) return jsonError("缺少 id", 400);
      const existing = await supabase(
        `/rest/v1/promo_codes?select=id,distribution_status&id=eq.${encodeURIComponent(id)}&limit=1`
      );
      if (!existing || existing.length === 0) return jsonError("未找到该兑换码", 404);
      if (existing[0].distribution_status !== "available") {
        return jsonError(`无法删除状态为 "${existing[0].distribution_status}" 的兑换码`, 400);
      }
      const deleted = await supabase(
        `/rest/v1/promo_codes?select=*&id=eq.${encodeURIComponent(id)}&distribution_status=eq.available`,
        { method: "DELETE", headers: supabaseHeaders("return=representation") }
      );
      if (!deleted || deleted.length === 0) {
        return jsonError("兑换码状态已变化，未删除", 409);
      }
      const oldData = deleted[0];

      // Insert audit log
      await supabase("/rest/v1/promo_code_logs", {
        method: "POST",
        headers: supabaseHeaders("return=minimal"),
        body: JSON.stringify({
          promo_code_id: id,
          action: "DELETE",
          previous_data: oldData,
          new_data: null,
          metadata: {}
        })
      });

      return json({ ok: true });
    } catch (e) {
      console.error("Promo code delete error:", e);
      return jsonError("Internal server error", 500);
    }
  }

  return jsonError("Method not allowed", 405);
}

async function handleAdminPromoCodeAllocate(request) {
  if (!(await isAdminRequest(request))) return jsonError("Unauthorized", 401);
  if (request.method !== "POST") return jsonError("Method not allowed", 405);
  if (!isSameOrigin(request)) return jsonError("Cross-origin request rejected", 403);
  try {
    const body = await request.json();
    const rows = await supabaseRpc("allocate_promo_code", {
      p_assigned_name: body.assigned_name ?? null,
      p_assigned_email: body.assigned_email ?? null,
      p_assigned_channel: body.assigned_channel ?? null,
      p_campaign: body.campaign ?? null,
      p_note: body.note ?? null,
      p_specific_code_id: body.specific_code_id ?? null
    });
    if (!rows || rows.length === 0) return jsonError("没有可用的兑换码", 409);
    return json(Array.isArray(rows) ? rows[0] : rows);
  } catch (e) {
    console.error("Promo code allocate error:", e);
    if (e instanceof Error && e.message.includes("No available")) return jsonError("没有可用的兑换码", 409);
    return jsonError("Internal server error", 500);
  }
}

async function handleAdminPromoCodeExport(request) {
  if (!(await isAdminRequest(request))) return jsonError("Unauthorized", 401);
  if (request.method !== "POST") return jsonError("Method not allowed", 405);
  if (!isSameOrigin(request)) return jsonError("Cross-origin request rejected", 403);
  try {
    const body = await request.json();
    const filters = body.filters || {};
    const includeFullCode = !!body.includeFullCode;

    const params = new URLSearchParams({ select: "*", order: "created_at.desc", limit: "100000" });
    applyPromoCodeFilters(params, filters);

    const codes = await supabase(`/rest/v1/promo_codes?${params}`);
    const csvHeaders = [
      "Code", "Code ID", "Distribution Status", "Microsoft Available",
      "Microsoft Redeemed", "Order", "Campaign", "Assigned To",
      "Channel", "Assigned At", "Expire At", "Note"
    ];

    const dataRows = (codes || []).map((c) => {
      const codeValue = includeFullCode ? c.code : maskPromoCode(c.code);
      const assignedTo = [c.assigned_to_name, c.assigned_to_email].filter(Boolean).join(" / ");
      return [
        escapeCsvField(codeValue),
        escapeCsvField(c.microsoft_code_id),
        c.distribution_status,
        c.microsoft_available == null ? "" : String(c.microsoft_available),
        c.microsoft_redeemed == null ? "" : String(c.microsoft_redeemed),
        escapeCsvField(c.raw_order_id || ""),
        escapeCsvField(c.campaign || ""),
        escapeCsvField(assignedTo),
        escapeCsvField(c.assigned_channel || ""),
        c.assigned_at || "",
        c.microsoft_expire_at || "",
        escapeCsvField(c.note || "")
      ].join(",");
    });

    const csv = [csvHeaders.join(","), ...dataRows].join("\n");
    return new Response(csv, {
      status: 200,
      headers: { "Content-Type": "text/plain; charset=utf-8", "Cache-Control": "no-store" }
    });
  } catch (e) {
    console.error("Promo code export error:", e);
    return jsonError("Internal server error", 500);
  }
}

async function handleAdminPromoCodePreview(request) {
  if (!(await isAdminRequest(request))) return jsonError("Unauthorized", 401);
  if (request.method !== "POST") return jsonError("Method not allowed", 405);
  if (!isSameOrigin(request)) return jsonError("Cross-origin request rejected", 403);
  try {
    const body = await request.json();
    const rows = body.rows || [];
    const microsoftCodeIds = rows.map((r) => r.microsoft_code_id);

    // Query existing codes that match the incoming microsoft_code_ids
    let existingCodes = [];
    if (microsoftCodeIds.length > 0) {
      const inValues = microsoftCodeIds
        .map((id) => `"${String(id).replace(/"/g, '\\"')}"`)
        .join(",");
      existingCodes = await supabase(
        `/rest/v1/promo_codes?select=*&microsoft_code_id=in.(${inValues})`
      );
    }

    const existingMap = new Map();
    for (const code of existingCodes) {
      existingMap.set(code.microsoft_code_id, code);
    }

    let newCount = 0;
    let existingCount = 0;
    let microsoftStatusChanges = 0;
    let unchangedCount = 0;

    for (const row of rows) {
      const existing = existingMap.get(row.microsoft_code_id);
      if (!existing) {
        newCount++;
      } else {
        existingCount++;
        const hasChanges =
          existing.microsoft_available !== row.microsoft_available ||
          existing.microsoft_redeemed !== row.microsoft_redeemed ||
          existing.microsoft_start_at !== row.microsoft_start_at ||
          existing.microsoft_expire_at !== row.microsoft_expire_at ||
          existing.redeem_url !== row.redeem_url ||
          existing.raw_order_id !== row.raw_order_id;
        if (hasChanges) {
          microsoftStatusChanges++;
        } else {
          unchangedCount++;
        }
      }
    }

    return json({
      filename: "",
      total_detected: rows.length,
      new_count: newCount,
      existing_count: existingCount,
      microsoft_status_changes: microsoftStatusChanges,
      unchanged_count: unchangedCount,
      errors: [],
      warnings: []
    });
  } catch (e) {
    console.error("Promo code preview error:", e);
    return jsonError("导入预览失败", 500);
  }
}

async function handleAdminPromoCodeDetail(request, id) {
  if (!(await isAdminRequest(request))) return jsonError("Unauthorized", 401);
  if (request.method !== "GET") return jsonError("Method not allowed", 405);
  try {
    const [codes, logs] = await Promise.all([
      supabase(`/rest/v1/promo_codes?select=*&id=eq.${encodeURIComponent(id)}&limit=1`),
      supabase(`/rest/v1/promo_code_logs?promo_code_id=eq.${encodeURIComponent(id)}&order=created_at.desc`)
    ]);
    if (!codes || codes.length === 0) return jsonError("未找到该兑换码", 404);
    return json({ code: codes[0], logs: logs || [] });
  } catch (e) {
    console.error("Promo code detail error:", e);
    return jsonError("Internal server error", 500);
  }
}

async function handleRequest(request) {
  const path = new URL(request.url).pathname.replace(/\/+$/, "") || "/";
  if (path === "/api/song-nominations") return handleSongNomination(request, CONFIG);
  if (path === "/api/incentives/admin/song-nominations") {
    return handleAdminNominations(request, CONFIG, isAdminRequest, isSameOrigin);
  }
  if (path === "/api/access" && request.method === "POST") {
    return handleAccess(request);
  }
  if (path === "/api/incentives/public" && request.method === "GET") {
    return handlePublic(request);
  }
  if (path === "/api/features" && request.method === "GET") {
    return handleFeatures();
  }
  if (path === "/api/app-update" && request.method === "GET") {
    return handleAppUpdate();
  }
  if (path === "/api/incentives/submissions" && request.method === "POST") {
    return handleSubmission(request);
  }
  if (path === "/api/incentives/likes" && request.method === "POST") {
    return handleLike(request);
  }
  if (path === "/api/incentives/admin/login" && request.method === "POST") {
    return handleLogin(request);
  }
  if (path === "/api/incentives/admin/logout" && request.method === "POST") {
    return handleLogout(request);
  }
  if (path === "/api/incentives/admin/submissions") {
    return handleAdminSubmissions(request);
  }
  if (path === "/api/incentives/admin/previews") {
    return handleAdminPreviews(request);
  }
  if (path === "/api/incentives/admin/features") {
    return handleAdminFeatures(request);
  }
  if (path === "/api/incentives/admin/app-update") {
    return handleAdminAppUpdate(request);
  }
  if (path === "/api/incentives/admin/promo-codes") {
    return handleAdminPromoCodes(request);
  }
  if (path === "/api/incentives/admin/promo-codes/allocate") {
    return handleAdminPromoCodeAllocate(request);
  }
  if (path === "/api/incentives/admin/promo-codes/export") {
    return handleAdminPromoCodeExport(request);
  }
  if (path === "/api/incentives/admin/promo-codes/preview") {
    return handleAdminPromoCodePreview(request);
  }
  if (path.startsWith("/api/incentives/admin/promo-codes/")) {
    const id = path.split("/").pop();
    if (id && id.length > 0) {
      return handleAdminPromoCodeDetail(request, id);
    }
  }
  if (path === "/api/incentives/admin/translate") {
    return handleAdminTranslation(request);
  }
  if (path === "/api/incentives/admin/access-logs") {
    return handleAdminAccessLogs(request);
  }
  return jsonError("Not found", 404);
}

export default {
  fetch(request) {
    return handleRequest(request);
  }
};
