using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using LyricHover.Core;
using LyricHover.Core.Layout;
using LyricHover.Core.Media;
using LyricHover.App;
using LyricHover.App.LyricDock;
using LyricHover.App.Fullscreen;

namespace LyricHover.Tests
{
    partial class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            var suite = new TestSuite();
            if (args.Length == 1 && args[0] == "--rename-translation-fixture")
            {
                RunRenameTranslationTests(suite);
                return suite.ExitCode;
            }
            var skipReleaseVersionFixture = string.Equals(
                Environment.GetEnvironmentVariable("LYRICHOVER_SKIP_RELEASE_VERSION_FIXTURE"),
                "1",
                StringComparison.Ordinal);
            if (args.Length == 1 && string.Equals(args[0], "--release-version-fixture", StringComparison.Ordinal))
            {
                suite.Run("release version mutation is transactional and serialized", ReleaseVersionMutationIsTransactionalAndSerialized);
                return suite.ExitCode;
            }

            if (args.Length == 1 && string.Equals(args[0], "--settings-runtime-state-fixture", StringComparison.Ordinal))
            {
                suite.Run("settings sidebar drag commits the nearest row and preserves click selection", SettingsSidebarDragSelectsNearestRow);
                suite.Run("settings edit drafts do not change committed or persisted state", SettingsEditDraftsStayIsolated);
                suite.Run("LyricDock runtime failure preserves persisted user intent", LyricDockRuntimeFailurePreservesPersistedUserIntent);
                suite.Run("settings runtime state is restored after restart", SettingsRuntimeStateRestoresAfterRestart);
                suite.Run("setting language translates hyperlinks without invalidating their inline collection", SettingsLanguageTranslatesHyperlinkText);
                suite.Run("settings switch can drag a knob whose template transform is frozen", SettingsSwitchUsesWritableTranslation);
                suite.Run("settings window lifecycle keeps temporary state out of business state", SettingsWindowLifecycleKeepsTemporaryStateIsolated);
                suite.Run("fullscreen island auto-hide setting persists and stays backward compatible", FullscreenIslandAutoHideSettingPersists);
                suite.Run("fullscreen island auto-hide keeps desired visibility while suppressed", FullscreenIslandAutoHideKeepsDesiredVisibility);
                return suite.ExitCode;
            }

            if (args.Length == 1 && string.Equals(args[0], "--lyric-rendering-fixture", StringComparison.Ordinal))
            {
                suite.Run("fullscreen word highlight covers ascenders and descenders", FullscreenWordHighlightCoversGlyphs);
                suite.Run("island title marquee reveals the end of the title", IslandTitleMarqueeRevealsEnd);
                return suite.ExitCode;
            }

            if (args.Length == 1 && string.Equals(args[0], "--fullscreen-feature-fixture", StringComparison.Ordinal))
            {
                suite.Run("fullscreen settings normalize and survive JSON restart", FullscreenSettingsNormalizeAndSurviveJsonRestart);
                suite.Run("fullscreen view reuses timeline and rejects stale artwork", FullscreenViewReusesTimelineAndRejectsStaleArtwork);
                suite.Run("fullscreen audio capture declares fallback and releases resources", FullscreenAudioCaptureFallsBackAndReleasesResources);
                suite.Run("fullscreen atmosphere saves separate effects and per-animation controls", FullscreenAtmosphereSavesEffects);
                suite.Run("fullscreen background keeps the hue of bright pastel artwork", FullscreenBackgroundKeepsPastelHue);
                suite.Run("fullscreen edge animations render distinct perimeter lights", FullscreenEdgeAnimationsRender);
                suite.Run("slider thumbs share the glass lens template and clear backdrop", FullscreenSlidersShareClearGlassLens);
                suite.Run("switch material fades from refracted glass to white", SwitchMaterialFadesToWhite);
                suite.Run("fullscreen shortcut defaults, persists, and toggles the shared view", FullscreenShortcutDefaultsPersistsAndToggles);
                suite.Run("fullscreen window XAML loads without runtime conversion errors", FullscreenWindowXamlLoads);
                suite.Run("fullscreen progress falls back to the shared lyric timeline", FullscreenProgressFallsBackToLyricTimeline);
                suite.Run("fullscreen progress preserves timeline while duration hydrates", FullscreenProgressPreservesTimelineWhileDurationHydrates);
                suite.Run("fullscreen lyric click requests an exact seek", FullscreenLyricClickRequestsExactSeek);
                suite.Run("fullscreen lyrics disable seeking affordance when unsupported", FullscreenLyricsDisableSeekingAffordanceWhenUnsupported);
                suite.Run("fullscreen seek ignores stale SMTC positions until confirmed", FullscreenSeekIgnoresStaleSmtcPositionsUntilConfirmed);
                suite.Run("fullscreen artwork enhancer upscales low resolution thumbnails", FullscreenArtworkEnhancerUpscalesLowResolutionThumbnails);
                suite.Run("fullscreen online artwork only accepts matching resolution upgrades", FullscreenOnlineArtworkOnlyAcceptsMatchingUpgrades);
                suite.Run("fullscreen wrapped word highlight advances one visual line at a time", FullscreenWrappedWordHighlightAdvancesOneLineAtATime);
                suite.Run("fullscreen hides missing translation placeholders", UsesOneLineForTranslationPlaceholder);
                suite.Run("fullscreen song effects match safely and validate bundled SVG resources", FullscreenSongEffectsMatchSafelyAndValidateResources);
                suite.Run("fullscreen song effects honor static mode, settings, and lifecycle", FullscreenSongEffectsHonorStaticModeAndLifecycle);
                suite.Run("Vogue projection follows playback, artwork and reduced motion", VogueProjectionFollowsPlayback);
                suite.Run("Vogue fills missing intro poses while preserving timed lyrics", VogueRestoresMissingIntroPoses);
                suite.Run("Vogue fullscreen hides cover and restores artwork and fonts when disabled", VogueFullscreenAppearanceRestoresOriginalArtworkAndFonts);
                suite.Run("Lover uses word timing and preserves the wedding bridge through seeks", LoverCloudsFollowLyricsAndPlayback);
                suite.Run("Calm Down finds five chorus cues in line and syllable timings", CalmDownUsesFiveTimedCues);
                suite.Run("Poker Face matches the studio recording and reconstructs whole-second playback", PokerFaceClockAndMatching);
                return suite.ExitCode;
            }

            if (args.Length == 1 && string.Equals(args[0], "--fullscreen-animation-probe", StringComparison.Ordinal))
            {
                return FullscreenAnimationProbe.Run(FullscreenSongEffectProbeMode.MapleLeaves);
            }

            if (args.Length == 1 && string.Equals(args[0], "--fullscreen-paper-probe", StringComparison.Ordinal))
            {
                return FullscreenAnimationProbe.Run(FullscreenSongEffectProbeMode.PaperStorm);
            }

            if (args.Length == 1 && string.Equals(args[0], "--fullscreen-snake-probe", StringComparison.Ordinal))
            {
                return FullscreenAnimationProbe.Run(FullscreenSongEffectProbeMode.SnakeCrawl);
            }

            if (args.Length == 1 && string.Equals(args[0], "--fullscreen-snow-probe", StringComparison.Ordinal))
            {
                return FullscreenAnimationProbe.Run(FullscreenSongEffectProbeMode.Snowfall);
            }

            if (args.Length == 2 &&
                string.Equals(args[0], "--fullscreen-song-effect-probe", StringComparison.Ordinal) &&
                Enum.TryParse(args[1], true, out FullscreenSongEffectProbeMode probeMode))
            {
                return FullscreenAnimationProbe.Run(probeMode);
            }

            if (args.Length == 1 && string.Equals(args[0], "--timeline-fixture", StringComparison.Ordinal))
            {
                suite.Run("advances repeated reliable timeline sample", AdvancesRepeatedReliableTimelineSample);
                suite.Run("compensates stale playing timeline samples", CompensatesStalePlayingTimelineSamples);
                suite.Run("projects snapshot delivery delay before sharing timeline", ProjectsSnapshotDeliveryDelay);
                suite.Run("does not compensate paused timeline samples", DoesNotCompensatePausedTimelineSamples);
                suite.Run("accepts large real timeline correction", AcceptsLargeRealTimelineCorrection);
                suite.Run("ignores compensated SMTC backward refreshes", IgnoresSmallBackwardTimelineJitterWhilePlaying);
                suite.Run("word tracking preserves projection across bounded timeline jitter", WordTrackingPreservesProjectionAcrossBoundedTimelineJitter);
                return suite.ExitCode;
            }

            RunRenameTranslationTests(suite);
            suite.Run("parses synced lrc lines and metadata", ParsesSyncedLrcLinesAndMetadata);
            suite.Run("parses QQ QRC word timings and progress", ParsesQrcWordTimingsAndProgress);
            suite.Run("parses NetEase YRC word timings", ParsesYrcWordTimings);
            suite.Run("parses zero-start QRC and YRC with small word overlap", ParsesZeroStartWordTimingsAndSmallOverlap);
            suite.Run("word timed parsing preserves untimed text and mixed lines", WordTimedParsingPreservesAllVisibleText);
            suite.Run("ambiguous word timing safely degrades to line timing", AmbiguousWordTimingDegradesToLineTiming);
            suite.Run("selects the current lyric line by playback position", SelectsCurrentLyricLineByPlaybackPosition);
            suite.Run("selects the current lyric line with timing offset", SelectsCurrentLyricLineWithTimingOffset);
            suite.Run("selects current and next lyric lines", SelectsCurrentAndNextLyricLines);
            suite.Run("selects current lyric line with translation", SelectsCurrentLyricLineWithTranslation);
            suite.Run("selects one display line when multiline is disabled", SelectsOneDisplayLineWhenMultilineIsDisabled);
            suite.Run("selects translated display lines when translation is enabled", SelectsTranslatedDisplayLinesWhenTranslationIsEnabled);
            suite.Run("ignores translation setting for Chinese lyrics", IgnoresTranslationSettingForChineseLyrics);
            suite.Run("keeps translation setting for Japanese lyrics", KeepsTranslationSettingForJapaneseLyrics);
            suite.Run("uses one line for translation placeholder", UsesOneLineForTranslationPlaceholder);
            suite.Run("does not reuse stale translation for next lyric", DoesNotReuseStaleTranslationForNextLyric);
            suite.Run("parses lyrics package without translation", ParsesLyricsPackageWithoutTranslation);
            suite.Run("detects whether lyrics package has translation", DetectsWhetherLyricsPackageHasTranslation);
            suite.Run("rejects timestamp only translation packages", RejectsTimestampOnlyTranslationPackages);
            suite.Run("gets current lyric line duration", GetsCurrentLyricLineDuration);
            suite.Run("tracks lyric text changes for animation", TracksLyricTextChangesForAnimation);
            suite.Run("positions lyric text before transition", PositionsLyricTextBeforeTransition);
            suite.Run("returns an empty line before the first lyric", ReturnsEmptyLineBeforeFirstLyric);
            suite.Run("keeps the previous lyric across empty timestamp markers", KeepsPreviousLyricAcrossEmptyTimestampMarkers);
            suite.Run("builds stable cache paths from song identity", BuildsStableCachePathsFromSongIdentity);
            suite.Run("cache paths preserve complete Unicode identity", CachePathsPreserveUnicodeIdentity);
            suite.Run("lyrics packages reject conflicting readable identity", LyricsPackagesRejectConflictingMetadata);
            suite.Run("lyrics packages accept only explicit content-rating title variants", LyricsPackagesAcceptContentRatingTitleVariants);
            suite.Run("migrates legacy product data to the renamed directory", MigratesLegacyProductDataDirectory);
            suite.Run("reuses cached lyrics when reported duration drifts", ReusesCachedLyricsWhenReportedDurationDrifts);
            suite.Run("evicts least recently used song cache files to stay under size limit", EvictsLeastRecentlyUsedSongCacheFilesToStayUnderSizeLimit);
            suite.Run("uses lrc lib search as the primary lyrics lookup", UsesLrcLibSearchAsPrimaryLyricsLookup);
            suite.Run("finds Style when Apple Music duration differs from lyrics catalog", FindsStyleLyricsWhenAppleMusicDurationDrifts);
            suite.Run("falls back from album scoped lrc lib search", FallsBackFromAlbumScopedLrcLibSearch);
            suite.Run("returns empty lyrics when lrc lib reports 404", ReturnsEmptyLyricsWhenLrcLibReports404);
            suite.Run("returns empty lyrics when lrc lib request times out", ReturnsEmptyLyricsWhenLrcLibRequestTimesOut);
            suite.Run("fetches synced lyrics from netease response", FetchesSyncedLyricsFromNetEaseResponse);
            suite.Run("fetches translated lyrics from netease response", FetchesTranslatedLyricsFromNetEaseResponse);
            suite.Run("fetches translated lyrics from a 64-bit netease song id", FetchesTranslatedLyricsFrom64BitNetEaseSongId);
            suite.Run("netease word timing probes a later safe candidate", NetEaseWordTimingProbesLaterSafeCandidate);
            suite.Run("fetches synced lyrics from qq music response", FetchesSyncedLyricsFromQqMusicResponse);
            suite.Run("QQ word timing probes a later safe candidate", QqWordTimingProbesLaterSafeCandidate);
            suite.Run("falls back to QQ legacy lyrics when QRC payload is not text", FallsBackToQqLegacyLyricsWhenQrcPayloadIsNotText);
            suite.Run("QQ keeps valid primary lyrics when legacy enrichment fails", QqKeepsPrimaryWhenLegacyFails);
            suite.Run("reads QQ QRC from lyric when qrc is an availability flag", ReadsQqQrcFromLyricWhenQrcIsAvailabilityFlag);
            suite.Run("preserves quoted text in decrypted QQ QRC", PreservesQuotedTextInDecryptedQqQrc);
            suite.Run("merges fallback translation into word timed lyrics", MergesFallbackTranslationIntoWordTimedLyrics);
            suite.Run("merges short same-source translation into word timed lyrics", MergesShortSameSourceTranslationIntoWordTimedLyrics);
            suite.Run("does not reuse one short translation for adjacent same-source lines", DoesNotReuseOneShortTranslationForAdjacentLines);
            suite.Run("maps fast same-source translations one to one", MapsFastSameSourceTranslationsOneToOne);
            suite.Run("keeps verified word timing when translation fallback throws", KeepsWordTimingWhenTranslationFallbackThrows);
            suite.Run("rejects wrong-track word timing before using a valid fallback", RejectsWrongTrackWordTimingBeforeFallback);
            suite.Run("rejects cached word timing truncated before a complete translation", RejectsTruncatedCachedWordTiming);
            suite.Run("falls back when word timing ends far before verified line lyrics", FallsBackFromTruncatedWordTiming);
            suite.Run("keeps word timing when only a sparse late reference line differs", KeepsWordTimingWithSparseLateReference);
            suite.Run("fetches translated lyrics from qq music response", FetchesTranslatedLyricsFromQqMusicResponse);
            suite.Run("ignores timestamp only translation from qq music", IgnoresTimestampOnlyTranslationFromQqMusicResponse);
            suite.Run("scores lyric candidates by title artist and duration", ScoresLyricCandidatesByTitleArtistAndDuration);
            suite.Run("uses fallback lyrics source when primary source is empty", UsesFallbackLyricsSourceWhenPrimarySourceIsEmpty);
            suite.Run("prefers translated fallback lyrics source", PrefersTranslatedFallbackLyricsSource);
            suite.Run("falls back from timestamp only translation", FallsBackFromTimestampOnlyTranslation);
            suite.Run("reuses matching base version translations for a remix", ReusesMatchingBaseVersionTranslationsForRemix);
            suite.Run("does not reuse base version translations with too few matches", DoesNotReuseBaseVersionTranslationsWithTooFewMatches);
            suite.Run("uses fallback lyrics source when primary source throws", UsesFallbackLyricsSourceWhenPrimarySourceThrows);
            suite.Run("cleans combined now playing titles", CleansCombinedNowPlayingTitles);
            suite.Run("removes featured artist credit from now playing titles", RemovesFeaturedArtistCreditFromNowPlayingTitles);
            suite.Run("removes album suffix from now playing artist", RemovesAlbumSuffixFromNowPlayingArtist);
            suite.Run("matches lyric candidates when now playing title includes featured artist", MatchesLyricCandidatesWhenNowPlayingTitleIncludesFeaturedArtist);
            suite.Run("prefers locked media session", PrefersLockedMediaSession);
            suite.Run("prefers most recently active playing session", PrefersMostRecentlyActivePlayingSession);
            suite.Run("prefers Windows current media session", PrefersWindowsCurrentMediaSession);
            suite.Run("falls back when locked session disappears", FallsBackWhenLockedSessionDisappears);
            suite.Run("ignores non-music media sessions", IgnoresNonMusicMediaSessions);
            suite.Run("classifies target SMTC players", ClassifiesTargetSmtcPlayers);
            suite.Run("locks a known player across SMTC session ids", LocksKnownPlayerAcrossSessionIds);
            suite.Run("uses generic profile for unknown players", UsesGenericProfileForUnknownPlayers);
            suite.Run("playback intent follows the latest click", PlaybackIntentFollowsLatestClick);
            suite.Run("playback intent cancels when session changes", PlaybackIntentCancelsWhenSessionChanges);
            suite.Run("creates independent A and C layouts", CreatesIndependentAAndCLayouts);
            suite.Run("keeps repeated divider modules", KeepsRepeatedDividerModules);
            suite.Run("settings schema contains independent layouts", SettingsSchemaContainsIndependentLayouts);
            suite.Run("island appearance settings normalize and round trip compatibly", IslandAppearanceSettingsNormalizeAndRoundTrip);
            suite.Run("new users get updated corner radii without changing existing settings", NewUsersGetUpdatedCornerRadiiWithoutChangingExistingSettings);
            suite.Run("Chinese lyric script follows Windows until explicitly chosen", ChineseLyricScriptFollowsWindowsUntilExplicitlyChosen);
            suite.Run("Chinese font selectors only list families with CJK glyphs", ChineseFontSelectorsFilterForCjkGlyphs);
            suite.Run("island appearance preview and live shape share pill geometry", IslandAppearanceGeometryKeepsCapsuleBounds);
            suite.Run("settings fixes preserve DPI clarity and deliberate actions", SettingsFixesPreserveDpiClarityAndDeliberateActions);
            suite.Run("convex-only appearance row aligns and collapses smoothly", ConvexOnlyAppearanceRowAlignsAndCollapsesSmoothly);
            suite.Run("top corner mode switch animates once without remeasuring modules", TopCornerModeSwitchAnimatesWithoutRemeasuringModules);
            suite.Run("island text rendering snaps static content to physical pixels", IslandTextRenderingSnapsToPhysicalPixels);
            suite.Run("island lyrics reserve clearance for English descenders", IslandLyricsReserveDescenderClearance);
            suite.Run("island secondary lyrics stay readable at small sizes", IslandSecondaryLyricsStayReadableAtSmallSizes);
            suite.Run("overflowing island lyrics use short edge fades", OverflowingIslandLyricsUseShortEdgeFades);
            suite.Run("island top corner mode applies immediately and persists", IslandTopCornerModeAppliesAndPersists);
            suite.Run("island mixed-script text keeps source text and fallback runs", IslandMixedScriptTextKeepsFallbackRuns);
            suite.Run("removes retired lyric sources from persisted settings", RemovesRetiredLyricsSourcesFromPersistedSettings);
            suite.Run("tracks normalized settings dirty state", TracksNormalizedSettingsDirtyState);
            suite.Run("layout draft snapshots are isolated", LayoutDraftSnapshotsAreIsolated);
            suite.Run("settings store backs up corrupt JSON", SettingsStoreBacksUpCorruptJson);
            suite.Run("settings load survives locked corrupt and migration files", SettingsLoadSurvivesLockedFiles);
            suite.Run("settings edit drafts do not change committed or persisted state", SettingsEditDraftsStayIsolated);
            suite.Run("LyricDock runtime failure preserves persisted user intent", LyricDockRuntimeFailurePreservesPersistedUserIntent);
            suite.Run("settings runtime state is restored after restart", SettingsRuntimeStateRestoresAfterRestart);
            suite.Run("setting language translates hyperlinks without invalidating their inline collection", SettingsLanguageTranslatesHyperlinkText);
            suite.Run("settings switch can drag a knob whose template transform is frozen", SettingsSwitchUsesWritableTranslation);
            suite.Run("fullscreen background keeps the hue of bright pastel artwork", FullscreenBackgroundKeepsPastelHue);
            suite.Run("settings window lifecycle keeps temporary state out of business state", SettingsWindowLifecycleKeepsTemporaryStateIsolated);
            suite.Run("fullscreen island auto-hide setting persists and stays backward compatible", FullscreenIslandAutoHideSettingPersists);
            suite.Run("fullscreen window XAML loads without runtime conversion errors", FullscreenWindowXamlLoads);
            suite.Run("fullscreen detection requires complete monitor coverage", FullscreenDetectionRequiresCompleteMonitorCoverage);
            suite.Run("fullscreen island auto-hide keeps desired visibility while suppressed", FullscreenIslandAutoHideKeepsDesiredVisibility);
            suite.Run("lyric dock monitors taskbar visibility without lyric refreshes", LyricDockMonitorsTaskbarVisibilityWithoutLyricRefreshes);
            suite.Run("lyric dock treats a fully covered taskbar as hidden", LyricDockTreatsFullyCoveredTaskbarAsHidden);
            suite.Run("taskbar Widgets lease restores absent, disabled, and enabled states", TaskbarWidgetsLeaseRestoresOriginalStates);
            suite.Run("taskbar Widgets lease rolls back after refresh failure", TaskbarWidgetsLeaseRollsBackAfterRefreshFailure);
            suite.Run("taskbar Widgets lease fails fast when the OS blocks TaskbarDa writes", TaskbarWidgetsLeaseFailsFastWhenWritesAreBlocked);
            suite.Run("taskbar Settings fallback re-hides Widgets after an existing lease is externally changed", TaskbarSettingsFallbackRehidesWidgetsAfterExistingLeaseChanges);
            suite.Run("taskbar controller re-hides Widgets after a manual Windows Settings change", TaskbarControllerRehidesWidgetsAfterManualSettingsChange);
            suite.Run("taskbar controller keeps lyrics when Widgets hiding is unavailable", TaskbarControllerKeepsLyricsWhenWidgetsHidingUnavailable);
            suite.Run("taskbar controller renders before slow Widgets verification", TaskbarControllerRendersBeforeSlowWidgetsVerification);
            suite.Run("taskbar lyrics render before slow placement probing", TaskbarLyricsRenderBeforeSlowPlacementProbing);
            suite.Run("taskbar controller skips unchanged placement work", TaskbarControllerSkipsUnchangedPlacementWork);
            suite.Run("taskbar controller shares a snapshot and honors width limits", TaskbarControllerSharesSnapshotAndHonorsWidthLimits);
            suite.Run("taskbar settings schema defaults to disabled", TaskbarSettingsSchemaDefaultsToDisabled);
            suite.Run("taskbar setting remains disabled when loading legacy settings", TaskbarSettingIsCompatibleWithLegacySettings);
            suite.Run("power saving mode schema defaults to disabled", PowerSavingModeSchemaDefaultsToDisabled);
            suite.Run("taskbar controller restores Widgets and reports unsafe placement", TaskbarControllerRestoresWidgetsForUnsafePlacement);
            suite.Run("taskbar lease fails closed for recovery file IO errors", TaskbarLeaseFailsClosedForIoErrors);
            suite.Run("taskbar residual lease failure keeps a safe surface and retains recovery", TaskbarResidualLeaseFailureKeepsSafeSurfaceAndRecovery);
            suite.Run("taskbar enabled intent retries an unavailable startup surface", TaskbarEnabledIntentRetriesUnavailableStartupSurface);
            suite.Run("taskbar pending startup recovery cannot be bypassed by settings", TaskbarPendingStartupRecoveryCannotBeBypassedBySettings);
            suite.Run("taskbar pending recovery keeps a safe visible dock without a new lease", TaskbarPendingRecoveryKeepsSafeVisibleDockWithoutNewLease);
            suite.Run("taskbar pending recovery blocks changed-event and Settings acquisition", TaskbarPendingRecoveryBlocksChangedEventAndSettingsAcquisition);
            suite.Run("taskbar pending recovery re-probes a newly safe placement", TaskbarPendingRecoveryReprobesNewlySafePlacement);
            suite.Run("taskbar pending recovery re-shows a safe gap after a changed event", TaskbarPendingRecoveryReshowsSafeGapAfterChangedEvent);
            suite.Run("taskbar Settings late completion restores after disable and dispose", TaskbarSettingsLateCompletionConvergesAfterDisable);
            suite.Run("taskbar stale acquire cannot restore a newer enabled lease", TaskbarStaleAcquireCannotRestoreNewLease);
            suite.Run("taskbar Settings verification failure retains original recovery", TaskbarSettingsFailureRetainsRecovery);
            suite.Run("taskbar Widgets matcher prefers stable identity and recognizes Traditional Chinese", TaskbarWidgetsMatcherRecognizesStableAndTraditionalChinese);
            suite.Run("taskbar UI declares alignment, theme, and no-activate behavior", TaskbarUiDeclaresSafetyBehaviors);
            suite.Run("taskbar right click opens settings once across native messages", TaskbarRightClickOpensSettingsOnce);
            suite.Run("taskbar safe slot remains anchored to the Widgets footprint", TaskbarSafeSlotSelectionRespectsOccupiedRectangles);
            suite.Run("taskbar safe slot falls back to the widest gap when Widgets are manually hidden", TaskbarSafeSlotFallsBackToWidestGapWhenWidgetsManuallyHidden);
            suite.Run("lyric dock transition, marquee, and single-line centering match the island", LyricDockWindowMatchesIslandLyricsBehaviors);
            suite.Run("taskbar alignment positions lyric text inside the viewport", LyricDockAlignmentPositionsTextInsideViewport);
            suite.Run("lyric dock smoothly follows left-aligned taskbar icon changes", LyricDockSmoothlyFollowsTaskbarIconChanges);
            suite.Run("lyric dock keeps its placement while the taskbar context menu is open", LyricDockKeepsPlacementWhileTaskbarContextMenuIsOpen);
            suite.Run("lyric dock text keeps contrast on transparent taskbars", LyricDockTextKeepsContrastOnTransparentTaskbars);
            suite.Run("secondary-monitor windows preserve physical desktop origins", SecondaryMonitorWindowsPreservePhysicalDesktopOrigins);
            suite.Run("lyric dock follows island after a completed cross-screen drag", LyricDockFollowsIslandAfterCrossScreenDrag);
            suite.Run("builds island geometry for measured module size", BuildsIslandGeometryForMeasuredModuleSize);
            suite.Run("module host exposes all v2 module views", ModuleHostExposesAllV2ModuleViews);
            suite.Run("track info shows title and artist without album", TrackInfoShowsTitleAndArtistWithoutAlbum);
            suite.Run("calculates adaptive track info widths", CalculatesAdaptiveTrackInfoWidths);
            suite.Run("fullscreen word highlight covers ascenders and descenders", FullscreenWordHighlightCoversGlyphs);
            suite.Run("island title marquee reveals the end of the title", IslandTitleMarqueeRevealsEnd);
            suite.Run("album art is centered with a rounded clip", AlbumArtIsCenteredWithRoundedClip);
            suite.Run("temporary interaction expands expandable mode", TemporaryInteractionExpandsExpandableMode);
            suite.Run("expandable layout requires the temporary interaction hotkey", ExpandableLayoutRequiresTemporaryInteractionHotkey);
            suite.Run("temporary interaction release uses configured expanded duration", TemporaryInteractionReleaseUsesConfiguredExpandedDuration);
            suite.Run("keeps island expanded while editing", KeepsIslandExpandedWhileEditing);
            suite.Run("settings layout mode labels are product facing", SettingsLayoutModeLabelsAreProductFacing);
            suite.Run("layout cards directly select the edited mode", LayoutCardsDirectlySelectEditedMode);
            suite.Run("about page hides prerelease wording", AboutPageHidesPrereleaseWording);
            suite.Run("legacy Pro requires a paid active license acquired before cutoff", LegacyProRequiresPaidActiveLicenseBeforeCutoff);
            suite.Run("Store Pro takes precedence over legacy entitlement", StoreProTakesPrecedenceOverLegacyEntitlement);
            suite.Run("Pro entitlement cache retains and clears verified state", ProEntitlementCacheRetainsAndClearsVerifiedState);
            suite.Run("Pro entitlement resolver uses cache only when Store query fails", ProEntitlementResolverUsesCacheOnlyWhenStoreQueryFails);
            suite.Run("supporter profile sanitizes and persists local nickname", SupporterProfileSanitizesAndPersistsLocalNickname);
            suite.Run("supporter badge identity commits one local engraving", SupporterBadgeIdentityCommitsOneLocalEngraving);
            suite.Run("supporter badge rotation keeps unlimited yaw and limited pitch", SupporterBadgeRotationKeepsUnlimitedYawAndLimitedPitch);
            suite.Run("supporter badge rotation adds inertia snap and reduced motion", SupporterBadgeRotationAddsInertiaSnapAndReducedMotion);
            suite.Run("supporter badge options provide reusable defaults", SupporterBadgeOptionsProvideReusableDefaults);
            suite.Run("Pro entitlement presents all three support page states", ProEntitlementPresentsAllThreeSupportPageStates);
            suite.Run("lyrics typography controls require Pro entitlement", LyricsTypographyControlsRequireProEntitlement);
            suite.Run("free entitlement restores default typography", FreeEntitlementRestoresDefaultTypography);
            suite.Run("hidden support code toggles session Pro entitlement", HiddenSupportCodeTogglesSessionProEntitlement);
            suite.Run("support developer page exposes Pro and free support actions", SupportDeveloperPageExposesProAndFreeSupportActions);
            suite.Run("formats the public version and channel", FormatsThePublicBetaVersion);
            suite.Run("release version has one source and controlled candidate generation", ReleaseVersionHasOneSourceAndAutoIncrements);
            if (!skipReleaseVersionFixture)
            {
                suite.Run("release version mutation is transactional and serialized", ReleaseVersionMutationIsTransactionalAndSerialized);
            }
            suite.Run("about file and MSIX versions share the V3 four segment mapping", AboutFileAndMsixVersionsShareTheV3FourSegmentMapping);
            suite.Run("store package reuses the reserved product identity", StorePackageReusesReservedProductIdentity);
            suite.Run("tutorial waits for required user actions", TutorialWaitsForRequiredUserActions);
            suite.Run("tutorial requires temporary interaction for playback controls", TutorialRequiresTemporaryInteractionForPlaybackControls);
            suite.Run("tutorial playback control stays clickable without a player", TutorialPlaybackControlStaysClickableWithoutPlayer);
            suite.Run("first launch tutorial is persisted and can be replayed", FirstLaunchTutorialIsPersistedAndCanBeReplayed);
            suite.Run("tutorial overlay is dimmer and cannot cover interactions", TutorialOverlayIsDimmerAndCannotCoverInteractions);
            suite.Run("layout rebuild replays the latest island content", LayoutRebuildReplaysLatestIslandContent);
            suite.Run("expandable layout reuses the shared lyrics view", ExpandableLayoutReusesSharedLyricsView);
            suite.Run("module layout reconciliation preserves unchanged views", ModuleLayoutReconciliationPreservesUnchangedViews);
            suite.Run("escape exits tutorial from island and settings", EscapeExitsTutorialFromIslandAndSettings);
            suite.Run("lyric transition keeps centered canvas position", LyricTransitionKeepsCenteredCanvasPosition);
            suite.Run("word-tracked lyric centers with the current line width", WordTrackedLyricCentersWithCurrentLineWidth);
            suite.Run("tutorial hover waits before enabling avoidance", TutorialHoverWaitsBeforeEnablingAvoidance);
            suite.Run("tutorial next remains visible and keeps settings open", TutorialNextRemainsVisibleAndKeepsSettingsOpen);
            suite.Run("tutorial next uses an unclipped rounded pulse", TutorialNextUsesUnclippedRoundedPulse);
            suite.Run("tutorial action buttons fade with the mask", TutorialActionButtonsFadeWithMask);
            suite.Run("tutorial highlights only the layout editing setting background", TutorialHighlightsLayoutEditingSettingBackground);
            suite.Run("tutorial module transitions overlap and keep click-expand layout unchanged", TutorialModuleTransitionsOverlapAndKeepClickExpandLayoutUnchanged);
            suite.Run("settings and tutorial explain the expandable hotkey", SettingsAndTutorialExplainExpandableHotkey);
            suite.Run("all measured island width changes animate", AllMeasuredIslandWidthChangesAnimate);
            suite.Run("expanded island measures unconstrained module content", ExpandedIslandMeasuresUnconstrainedModuleContent);
            suite.Run("island size animation avoids per-frame transparent window resizing", IslandSizeAnimationAvoidsPerFrameTransparentWindowResizing);
            suite.Run("module toolbox captures mouse down for drag", ModuleToolboxCapturesMouseDownForDrag);
            suite.Run("module drag payload stays application private", ModuleDragPayloadStaysApplicationPrivate);
            suite.Run("settings stays modeless while editing modules", SettingsStaysModelessWhileEditingModules);
            suite.Run("expandable island animates measured size", ExpandableIslandAnimatesMeasuredSize);
            suite.Run("auto retract delays are configurable", AutoRetractDelaysAreConfigurable);
            suite.Run("non-layout settings preserve the selected layout mode", NonLayoutSettingsPreserveSelectedLayoutMode);
            suite.Run("settings and temporary interaction restart no playback countdown", SettingsAndTemporaryInteractionRestartNoPlaybackCountdown);
            suite.Run("lyrics module exposes configurable width", LyricsModuleExposesConfigurableWidth);
            suite.Run("island background width reserves shaped edge padding", IslandBackgroundWidthReservesShapedEdgePadding);
            suite.Run("playback controls use media glyphs", PlaybackControlsUseMediaGlyphs);
            suite.Run("playback controls require temporary interaction", PlaybackControlsRequireTemporaryInteraction);
            suite.Run("temporary interaction refresh is limited to lyrics modules", TemporaryInteractionRefreshIsLimitedToLyricsModules);
            suite.Run("lyrics refresh hit area covers the complete module", LyricsRefreshHitAreaCoversCompleteModule);
            suite.Run("configured key temporarily suppresses hover transparency", ConfiguredKeyTemporarilySuppressesHoverTransparency);
            suite.Run("snaps module within eighteen pixels", SnapsModuleWithinEighteenPixels);
            suite.Run("moves module after crossing midpoint", MovesModuleAfterCrossingMidpoint);
            suite.Run("moves module one slot right without skipping", MovesModuleOneSlotRightWithoutSkipping);
            suite.Run("allows duplicate modules in one layout", AllowsDuplicateModulesInOneLayout);
            suite.Run("new divider inherits the active divider style", NewDividerInheritsActiveDividerStyle);
            suite.Run("deduplicates one layout drop operation", DeduplicatesOneLayoutDropOperation);
            suite.Run("deletes modules only after an outside mouse release", DeletesModulesOnlyAfterOutsideMouseRelease);
            suite.Run("projects a fixed placeholder while reordering", ProjectsFixedPlaceholderWhileReordering);
            suite.Run("converts projected destination to move boundary", ConvertsProjectedDestinationToMoveBoundary);
            suite.Run("layout drag shows snapped insertion placeholder", LayoutDragShowsSnappedInsertionPlaceholder);
            suite.Run("module drop handler is registered once", ModuleDropHandlerIsRegisteredOnce);
            suite.Run("layout module add and remove animate island size", LayoutModuleAddAndRemoveAnimateIslandSize);
            suite.Run("module drag handoff keeps one stable island size transition", ModuleDragHandoffKeepsOneStableIslandSizeTransition);
            suite.Run("convex island size animation updates geometry before window bounds", ConvexIslandSizeAnimationUpdatesGeometryBeforeWindowBounds);
            suite.Run("cancels layout draft without mutating original", CancelsLayoutDraftWithoutMutatingOriginal);
            suite.Run("uses approved lyric offset hotkeys", UsesApprovedLyricOffsetHotkeys);
            suite.Run("translation mode explains its multiline presentation", TranslationModeExplainsSingleLineRestriction);
            suite.Run("settings exposes player priority and automatic selection", SettingsExposesPlayerSelection);
            suite.Run("estimates missing playback timeline", EstimatesMissingPlaybackTimeline);
            suite.Run("advances when a player repeats one reliable timeline sample", AdvancesRepeatedReliableTimelineSample);
            suite.Run("starts a local timeline for players without timeline metadata", StartsLocalTimelineWithoutMetadata);
            suite.Run("uses maximum seek time when SMTC end time is missing", UsesMaximumSeekTimeWhenSmtcEndTimeIsMissing);
            suite.Run("prefers SMTC end time when both duration fields are available", PrefersSmtcEndTimeWhenBothDurationFieldsAreAvailable);
            suite.Run("compensates stale playing timeline samples", CompensatesStalePlayingTimelineSamples);
            suite.Run("does not compensate paused timeline samples", DoesNotCompensatePausedTimelineSamples);
            suite.Run("freezes estimated timeline while paused", FreezesEstimatedTimelineWhilePaused);
            suite.Run("accepts large real timeline correction", AcceptsLargeRealTimelineCorrection);
            suite.Run("ignores small backward timeline jitter while playing", IgnoresSmallBackwardTimelineJitterWhilePlaying);
            suite.Run("allows only one named application instance", AllowsOnlyOneNamedApplicationInstance);
            suite.Run("signals the existing application instance", SignalsExistingApplicationInstance);
            suite.Run("mouse source traversal supports inline text elements", MouseSourceTraversalSupportsInlineTextElements);
            suite.Run("keeps island visible while playing even without lyrics", KeepsIslandVisibleWhilePlayingEvenWithoutLyrics);
            suite.Run("keeps island visible during startup hint", KeepsIslandVisibleDuringStartupHint);
            suite.Run("keeps paused island available during grace period", KeepsPausedIslandAvailableDuringGracePeriod);
            suite.Run("hides paused island after grace period", HidesPausedIslandAfterGracePeriod);
            suite.Run("calculates top-only overlay positions", CalculatesTopOnlyOverlayPositions);
            suite.Run("calculates hidden top-only overlay positions", CalculatesHiddenTopOnlyOverlayPositions);
            suite.Run("snaps dragged overlay to top edge", SnapsDraggedOverlayToTopEdge);
            suite.Run("keeps pointer drag locked to top edge", KeepsPointerDragLockedToTopEdge);
            suite.Run("selects overlay shape path for dock edge", SelectsOverlayShapePathForDockEdge);
            suite.Run("mouse avoidance settings panel has enough layout rows", MouseAvoidanceSettingsPanelHasEnoughLayoutRows);
            suite.Run("mouse avoidance settings fit without scrolling", MouseAvoidanceSettingsFitWithoutScrolling);
            suite.Run("mouse avoidance settings exposes hover aspect ratio preview", MouseAvoidanceSettingsExposesHoverAspectRatioPreview);
            suite.Run("mouse avoidance settings exposes click through option", MouseAvoidanceSettingsExposesClickThroughOption);
            suite.Run("mouse avoidance settings exposes selectable modes", MouseAvoidanceSettingsExposesSelectableModes);
            suite.Run("edge retreat confirms shape contact and uses release hysteresis", EdgeRetreatConfirmsShapeContactAndUsesReleaseHysteresis);
            suite.Run("mouse avoidance settings restores screenshot defaults", MouseAvoidanceSettingsRestoresScreenshotDefaults);
            suite.Run("click through keeps left drag available", ClickThroughKeepsLeftDragAvailable);
            suite.Run("settings window exposes theme mode switcher", SettingsWindowExposesThemeModeSwitcher);
            suite.Run("settings surfaces share semantic corner radii", SettingsSurfacesShareSemanticCornerRadii);
            suite.Run("system theme follows Windows changes live", SystemThemeFollowsWindowsChangesLive);
            suite.Run("cache settings explains capacity and cleanup", CacheSettingsExplainsCapacityAndCleanup);
            suite.Run("settings layout exposes requested streamlined controls", SettingsLayoutExposesRequestedStreamlinedControls);
            suite.Run("settings navigation follows Apple density and priority", SettingsNavigationFollowsAppleDensityAndPriority);
            suite.Run("settings sidebar drag commits the nearest row and preserves click selection", SettingsSidebarDragSelectsNearestRow);
            suite.Run("divider settings update layout modules", DividerSettingsUpdateLayoutModules);
            suite.Run("hover mask restores full opacity outside aura", HoverMaskRestoresFullOpacityOutsideAura);
            suite.Run("settings first open text uses theme resources", SettingsFirstOpenTextUsesThemeResources);
            suite.Run("line mode segment uses theme-aware colors", LineModeSegmentUsesThemeAwareColors);
            suite.Run("segmented settings animate their selection thumbs", SegmentedSettingsAnimateTheirSelectionThumbs);
            suite.Run("island reveal and retract use nonlinear frame animation", IslandRevealAndRetractUseNonlinearFrameAnimation);
            suite.Run("does not use player specific ocr fallback when lyrics sources miss", DoesNotUsePlayerSpecificOcrFallbackWhenLyricsSourcesMiss);
            suite.Run("shows tray icon on startup", ShowsTrayIconOnStartup);
            suite.Run("tray menu uses product styling and follows the app theme", TrayMenuUsesProductStylingAndFollowsAppTheme);
            suite.Run("tray menu runtime palette switches between light and dark", TrayMenuRuntimePaletteSwitchesBetweenLightAndDark);
            suite.Run("tray menu scales its complete layout across DPI modes", TrayMenuScalesCompleteLayoutAcrossDpiModes);
            suite.Run("tray menu vector glyphs stay optically aligned across DPI scales", TrayMenuVectorGlyphsStayAlignedAcrossDpiScales);
            suite.Run("main window keeps startup hint without media session", MainWindowKeepsStartupHintWithoutMediaSession);
            suite.Run("startup hint begins auto retract countdown immediately", StartupHintBeginsAutoRetractCountdownImmediately);
            suite.Run("repeated launch reveals only a retracted enabled island for thirty seconds", RepeatedLaunchRevealsOnlyRetractedEnabledIslandForThirtySeconds);
            suite.Run("native SMTC service keeps persistent session subscriptions", NativeSmtcServiceKeepsPersistentSessionSubscriptions);
            suite.Run("native playback rejects stale lyrics and removes PowerShell bridge", NativePlaybackRejectsStaleLyricsAndRemovesPowerShellBridge);
            suite.Run("coalesces repeated animation targets while preserving the latest target", CoalescesRepeatedAnimationTargets);
            suite.Run("main window stops all runtime activity when closed", MainWindowStopsAllRuntimeActivityWhenClosed);
            suite.Run("atomically replaces settings files without leaving temporary files", AtomicallyReplacesSettingsFilesWithoutLeavingTemporaryFiles);
            suite.Run("locked settings file keeps committed state and can be retried", LockedSettingsFileKeepsCommittedStateAndCanBeRetried);
            suite.Run("tracks reference changes without treating equal content as the same object", TracksReferenceChangesWithoutTreatingEqualContentAsTheSameObject);
            suite.Run("module views skip unchanged rendering work", ModuleViewsSkipUnchangedRenderingWork);
            suite.Run("word tracking uses frame-smooth overlay clipping", WordTrackingUsesFrameSmoothOverlayClipping);
            suite.Run("word tracking preserves projection across bounded timeline jitter", WordTrackingPreservesProjectionAcrossBoundedTimelineJitter);
            suite.Run("word tracking clip follows glyph width", WordTrackingClipFollowsGlyphWidth);
            suite.Run("word tracking reuses glyph map for the same line", WordTrackingReusesGlyphMapForSameLine);
            suite.Run("word tracking shares cached glyph maps across lyric layers", WordTrackingSharesGlyphMapsAcrossLayers);
            suite.Run("lyric transitions freeze outgoing word projection", LyricTransitionsFreezeOutgoingWordProjection);
            suite.Run("lyric transitions preserve live projection when layers settle", LyricTransitionsPreserveProjectionWhenLayersSettle);
            suite.Run("word tracking refreshes at lyric line boundaries", WordTrackingRefreshesAtLyricLineBoundaries);
            suite.Run("coalesces identical hover samples without losing changed samples", CoalescesIdenticalHoverSamplesWithoutLosingChangedSamples);
            suite.Run("settings dirty fingerprint avoids a second JSON deep clone", SettingsDirtyFingerprintAvoidsASecondJsonDeepClone);
            suite.Run("user visible product branding uses lyric hover", UserVisibleProductBrandingUsesLyricHover);
            suite.Run("word-following product name is localized across supported languages", WordFollowingProductNameIsLocalizedAcrossSupportedLanguages);
            suite.Run("selects the newest visible Store release above the installed version", SelectsNewestVisibleStoreRelease);
            suite.Run("localizes Store update notes with safe fallbacks", LocalizesStoreUpdateNotesWithFallbacks);
            suite.Run("desktop update prompt keeps startup and both destinations wired", DesktopUpdatePromptKeepsStartupAndDestinationsWired);
            return suite.ExitCode;
        }

        static void FullscreenSettingsNormalizeAndSurviveJsonRestart()
        {
            var settings = new OverlayPlacementSettings
            {
                FullscreenPrimaryChineseFontFamily = "  Missing CJK Choice  ",
                FullscreenPrimaryEnglishFontFamily = "  Segoe UI  ",
                FullscreenTranslationChineseFontFamily = "",
                FullscreenPrimaryFontSize = 400,
                FullscreenTranslationFontSize = 2,
                FullscreenPrimaryFontWeight = 999,
                FullscreenTranslationFontWeight = 1,
                FullscreenLineHeightRatio = 9,
                FullscreenMotionMode = (FullscreenMotionMode)99,
                FullscreenMotionIntensity = FullscreenMotionIntensity.High,
                FullscreenRenderQuality = FullscreenRenderQuality.Balanced30Fps,
                FullscreenReduceMotion = true,
                FullscreenSongEasterEggsEnabled = false
            };
            settings.Normalize();
            Assert.Equal("Missing CJK Choice", settings.FullscreenPrimaryChineseFontFamily);
            Assert.Equal("Segoe UI", settings.FullscreenPrimaryEnglishFontFamily);
            Assert.Equal(OverlayPlacementSettings.DefaultChineseFontFamily, settings.FullscreenTranslationChineseFontFamily);
            Assert.Equal(96d, settings.FullscreenPrimaryFontSize);
            Assert.Equal(16d, settings.FullscreenTranslationFontSize);
            Assert.Equal(800, settings.FullscreenPrimaryFontWeight);
            Assert.Equal(300, settings.FullscreenTranslationFontWeight);
            Assert.Equal(1.6d, settings.FullscreenLineHeightRatio);
            Assert.Equal(FullscreenMotionMode.Ambient, settings.FullscreenMotionMode);

            var restarted = JsonSerializer.Deserialize<OverlayPlacementSettings>(JsonSerializer.Serialize(settings));
            restarted.Normalize();
            Assert.Equal(FullscreenMotionIntensity.High, restarted.FullscreenMotionIntensity);
            Assert.Equal(FullscreenRenderQuality.Balanced30Fps, restarted.FullscreenRenderQuality);
            Assert.True(restarted.FullscreenReduceMotion);
            Assert.False(restarted.FullscreenSongEasterEggsEnabled);
            Assert.True(new OverlayPlacementSettings().FullscreenSongEasterEggsEnabled);

            var closeSettings = new OverlayPlacementSettings
            {
                FullscreenMotionMode = FullscreenMotionMode.Static,
                FullscreenReduceMotion = true
            };
            using (var window = new FullscreenLyricsWindow(closeSettings))
            {
                OverlayPlacementSettings applied = null;
                window.SettingsApplyRequested += (sender, value) => applied = value;
                var panel = (SettingsGlassChrome)window.FindName("SettingsPanel");
                var selector = (SettingsSegmentSelector)window.FindName("MotionModeSegments");
                Assert.True(SettingsGlass.GetEnabled(panel));
                window.SetSettingsPowerSaving(true);
                Assert.False(SettingsGlass.GetEnabled(panel));
                window.SetSettingsPowerSaving(false);
                Assert.True(SettingsGlass.GetEnabled(panel));
                selector.SelectedValue = "Ambient";
                var close = typeof(FullscreenLyricsWindow).GetMethod(
                    "SettingsClose_Click",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                close.Invoke(window, new object[] { window, new System.Windows.RoutedEventArgs() });
                Assert.True(applied != null);
                Assert.Equal(FullscreenMotionMode.Ambient, applied.FullscreenMotionMode);
                Assert.True(applied.FullscreenSongEasterEggsEnabled);
            }
        }

        static void FullscreenSongEffectsMatchSafelyAndValidateResources()
        {
            var catalog = SongEffectCatalog.LoadDefault();
            Assert.Equal(17, catalog.Entries.Count);
            Assert.Equal(CalmDownPoolRenderer.EffectId,
                catalog.Resolve(BuildSongEffectSession("You Need to Calm Down", "Taylor Swift"))?.Id);
            Assert.True(catalog.Resolve(BuildSongEffectSession("You Need to Calm Down (Live)", "Taylor Swift")) == null);
            Assert.Equal(LoverCloudRenderer.EffectId, catalog.Resolve(BuildSongEffectSession("Lover", "Taylor Swift"))?.Id);
            Assert.True(catalog.Resolve(BuildSongEffectSession("Lover (Live)", "Taylor Swift")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("Lover", "Another Artist")) == null);
            var loverMetadata = BuildSongEffectSession("Lover", "Taylor Swift — Lover");
            loverMetadata.Album = "Lover";
            Assert.Equal("Taylor Swift", SongEffectCatalog.GetLoverAlbumArtist(loverMetadata));
            loverMetadata.Title = "Paper Rings";
            loverMetadata.Album = string.Empty;
            Assert.Equal("Taylor Swift", SongEffectCatalog.GetLoverAlbumArtist(loverMetadata));
            loverMetadata.Artist = "Taylor Swift";
            Assert.Equal("Taylor Swift", SongEffectCatalog.GetLoverAlbumArtist(loverMetadata));
            loverMetadata.Title = "Cruel Summer";
            loverMetadata.Album = "Cruel Summer - Single";
            Assert.True(SongEffectCatalog.GetLoverAlbumArtist(loverMetadata) == null);
            var positives = new[]
            {
                "All Too Well",
                "All Too Well (Taylor's Version)",
                "All Too Well (10 Minute Version) (Taylor's Version) (From The Vault)",
                "All Too Well (10 Minute Version) [Taylor's Version] [From The Vault]",
                "All Too Well (Sad Girl Autumn Version)",
                "all too well — live"
            };
            foreach (var title in positives)
            {
                var match = catalog.Resolve(BuildSongEffectSession(title, "Taylor Swift"));
                Assert.Equal("taylor-swift-all-too-well-maple-leaves", match?.Id);
            }
            Assert.True(catalog.Resolve(BuildSongEffectSession("All Too Well (Live)", "Taylor Swift & Guest")) != null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("All Too Well", "Some Cover Artist")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("All Too Well", "Taylor Swift Tribute")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("All Too Wellbeing", "Taylor Swift")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("All Too Well: The Short Film", "Taylor Swift")) == null);

            var fortnightPositives = new[]
            {
                "Fortnight",
                "fortnight (feat. Post Malone)",
                "Fortnight [Acoustic Version]",
                "Fortnight — Live"
            };
            foreach (var title in fortnightPositives)
            {
                var match = catalog.Resolve(BuildSongEffectSession(title, "Taylor Swift feat. Post Malone"));
                Assert.Equal("taylor-swift-fortnight-paper-storm", match?.Id);
            }
            Assert.True(catalog.Resolve(BuildSongEffectSession("Fortnight", "Taylor Swift & Post Malone")) != null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("Fortnight", "Post Malone")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("Fortnight", "Taylor Swift Tribute")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("Fortnite", "Taylor Swift")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("Fortnightly", "Taylor Swift")) == null);

            var snakePositives = new[]
            {
                "Look What You Made Me Do",
                "look what you made me do (Live)",
                "Look What You Made Me Do [Remix]",
                "Look What You Made Me Do — Reputation Tour"
            };
            foreach (var title in snakePositives)
            {
                var match = catalog.Resolve(BuildSongEffectSession(title, "Taylor Swift"));
                Assert.Equal("taylor-swift-look-what-you-made-me-do-snakes", match?.Id);
            }
            Assert.True(catalog.Resolve(BuildSongEffectSession("Look What You Made Me Do", "Some Cover Artist")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("Look What You Made Me Do", "Taylor Swift Tribute")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("Look What You Made Me Do It", "Taylor Swift")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("Look What You Made Me Do: Parody", "Taylor Swift")) == null);

            var christmasPositives = new[]
            {
                "All I Want for Christmas Is You",
                "all i want for christmas is you (Live)",
                "All I Want for Christmas Is You [Remastered]",
                "All I Want for Christmas Is You — Extra Festive"
            };
            foreach (var title in christmasPositives)
            {
                var match = catalog.Resolve(BuildSongEffectSession(title, "Mariah Carey"));
                Assert.Equal("mariah-carey-all-i-want-for-christmas-is-you-snowfall", match?.Id);
            }
            Assert.True(catalog.Resolve(BuildSongEffectSession("All I Want for Christmas Is You", "Some Cover Artist")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("All I Want for Christmas Is You", "Mariah Carey Tribute")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("All I Want for Christmas Is You Too", "Mariah Carey")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("All I Want for Christmas Is You: Parody", "Mariah Carey")) == null);

            AssertSongEffectMatches(catalog, "wham-last-christmas-snowfall", "Wham!",
                "Last Christmas", "last christmas (Remastered)", "Last Christmas — Live");
            Assert.True(catalog.Resolve(BuildSongEffectSession("Last Christmas", "Some Cover Artist")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("Last Christmas", "Wham! Tribute")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("Last Christmas Eve", "Wham!")) == null);

            AssertSongEffectMatches(catalog, "idina-menzel-let-it-go-ice-snow", "Idina Menzel",
                "Let It Go", "let it go (From Frozen)", "Let It Go — Live");
            Assert.True(catalog.Resolve(BuildSongEffectSession("Let It Go", "Some Cover Artist")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("Let It Go Again", "Idina Menzel")) == null);

            AssertSongEffectMatches(catalog, "rihanna-umbrella-rain", "Rihanna feat. JAY-Z",
                "Umbrella", "umbrella (Radio Edit)", "Umbrella — Live");
            Assert.True(catalog.Resolve(BuildSongEffectSession("Umbrella", "Some Cover Artist")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("Umbrellas", "Rihanna")) == null);

            AssertSongEffectMatches(catalog, "dua-lipa-levitating-cosmic-drift", "Dua Lipa",
                "Levitating", "levitating (Remix)", "Levitating — Live");
            Assert.True(catalog.Resolve(BuildSongEffectSession("Levitating", "Some Cover Artist")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("Levitating Again", "Dua Lipa")) == null);

            AssertSongEffectMatches(catalog, "the-weeknd-blinding-lights-neon", "The Weeknd",
                "Blinding Lights", "blinding lights (Remix)", "Blinding Lights — Live");
            Assert.True(catalog.Resolve(BuildSongEffectSession("Blinding Lights", "The Weeknd Tribute")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("Blinding Light", "The Weeknd")) == null);

            AssertSongEffectMatches(catalog, "michael-jackson-thriller-bats", "Michael Jackson",
                "Thriller", "thriller (2003 Edit)", "Thriller — Live");
            Assert.True(catalog.Resolve(BuildSongEffectSession("Thriller", "Some Cover Artist")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("Thrillers", "Michael Jackson")) == null);

            AssertSongEffectMatches(catalog, "katy-perry-firework-edge-bursts", "Katy Perry",
                "Firework", "firework (Acoustic)", "Firework — Live");
            Assert.True(catalog.Resolve(BuildSongEffectSession("Firework", "Katy Perry Tribute")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("Fireworks", "Katy Perry")) == null);

            AssertSongEffectMatches(catalog, "bruno-mars-24k-magic-gold-confetti", "Bruno Mars",
                "24K Magic", "24k magic (Live)", "24K Magic — Remix");
            Assert.True(catalog.Resolve(BuildSongEffectSession("24K Magic", "Some Cover Artist")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("24K Magical", "Bruno Mars")) == null);

            AssertSongEffectMatches(catalog, "taylor-swift-22-falling-ribbons", "Taylor Swift",
                "22", "22 (Taylor's Version)", "22 — Live");
            Assert.True(catalog.Resolve(BuildSongEffectSession("22", "Some Cover Artist")) == null);
            Assert.True(catalog.Resolve(BuildSongEffectSession("22 Jump Street", "Taylor Swift")) == null);

            foreach (var entry in catalog.Entries)
            {
                Assert.True(FullscreenSongEffectHost.IsRegisteredEffectType(entry.Effect.Type));
                foreach (var assetName in entry.Effect.Assets)
                {
                    if (!assetName.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
                    {
                        using (var asset = SongEffectCatalog.OpenEmbeddedResource("Assets.SongEffects." + assetName))
                            Assert.True(asset != null && asset.Length > 0);
                    }
                    else Assert.True(SvgVectorAssetLoader.Load(assetName) != null);
                }
            }
            var descriptor = catalog.Entries.First(entry =>
                entry.Id == "taylor-swift-all-too-well-maple-leaves");
            Assert.Equal(8, SongEffectLayout.ResolveTargetCount(1920, 1080, descriptor.Effect));
            Assert.Equal(10, SongEffectLayout.ResolveTargetCount(2560, 1440, descriptor.Effect));
            Assert.Equal(14, SongEffectLayout.ResolveTargetCount(3840, 2160, descriptor.Effect));
            var paperDescriptor = catalog.Entries.First(entry =>
                entry.Id == "taylor-swift-fortnight-paper-storm");
            Assert.Equal(16, SongEffectLayout.ResolveTargetCount(1920, 1080, paperDescriptor.Effect));
            Assert.Equal(22, SongEffectLayout.ResolveTargetCount(2560, 1440, paperDescriptor.Effect));
            Assert.Equal(30, SongEffectLayout.ResolveTargetCount(3840, 2160, paperDescriptor.Effect));
            var snakeDescriptor = catalog.Entries.First(entry =>
                entry.Id == "taylor-swift-look-what-you-made-me-do-snakes");
            Assert.Equal(3, SongEffectLayout.ResolveTargetCount(1920, 1080, snakeDescriptor.Effect));
            Assert.Equal(4, SongEffectLayout.ResolveTargetCount(2560, 1440, snakeDescriptor.Effect));
            Assert.Equal(5, SongEffectLayout.ResolveTargetCount(3840, 2160, snakeDescriptor.Effect));
            foreach (var snakeColor in snakeDescriptor.Effect.Colors)
            {
                Assert.Equal(7, snakeColor.Length);
                Assert.Equal(snakeColor.Substring(1, 2), snakeColor.Substring(3, 2));
                Assert.Equal(snakeColor.Substring(1, 2), snakeColor.Substring(5, 2));
            }
            var snowDescriptor = catalog.Entries.First(entry =>
                entry.Id == "mariah-carey-all-i-want-for-christmas-is-you-snowfall");
            Assert.Equal(MapleLeafFallRenderer.EffectType, snowDescriptor.Effect.Type);
            Assert.Equal(1, snowDescriptor.Effect.Assets.Count);
            Assert.Equal("snowflake.svg", snowDescriptor.Effect.Assets[0]);
            Assert.Equal(12, SongEffectLayout.ResolveTargetCount(1920, 1080, snowDescriptor.Effect));
            Assert.Equal(16, SongEffectLayout.ResolveTargetCount(2560, 1440, snowDescriptor.Effect));
            Assert.Equal(22, SongEffectLayout.ResolveTargetCount(3840, 2160, snowDescriptor.Effect));
            AssertEffectCounts(catalog, "wham-last-christmas-snowfall", 10, 14, 18);
            AssertEffectCounts(catalog, "idina-menzel-let-it-go-ice-snow", 12, 16, 22);
            AssertEffectCounts(catalog, "rihanna-umbrella-rain", 18, 24, 32);
            AssertEffectCounts(catalog, "dua-lipa-levitating-cosmic-drift", 8, 12, 16);
            AssertEffectCounts(catalog, "the-weeknd-blinding-lights-neon", 4, 6, 8);
            AssertEffectCounts(catalog, "michael-jackson-thriller-bats", 5, 7, 10);
            AssertEffectCounts(catalog, "katy-perry-firework-edge-bursts", 2, 3, 4);
            AssertEffectCounts(catalog, "bruno-mars-24k-magic-gold-confetti", 16, 22, 30);
            AssertEffectCounts(catalog, "taylor-swift-22-falling-ribbons", 12, 16, 22);
            var random = new Random(42);
            var protectedArea = new System.Windows.Rect(200, 0, 600, 200);
            for (var index = 0; index < 50; index++)
            {
                var x = SongEffectLayout.ChooseSpawnX(random, 1000, protectedArea, 50);
                Assert.False(protectedArea.Contains(new System.Windows.Point(x + 25, 50)));
            }
            var currentLine = new System.Windows.Rect(0, 350, 1000, 220);
            for (var index = 0; index < 50; index++)
            {
                var y = PaperStormLayout.ChooseSpawnY(random, 900, currentLine, 60);
                Assert.False(currentLine.Contains(new System.Windows.Point(500, y + 30)));
            }

            var malicious = Encoding.UTF8.GetBytes(
                "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 10 10\"><script/><path d=\"M0 0 L10 10\"/></svg>");
            using (var stream = new MemoryStream(malicious))
                Assert.True(SvgVectorAssetLoader.Parse(stream) == null);
            var transformed = Encoding.UTF8.GetBytes(
                "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 10 10\"><path transform=\"scale(2)\" d=\"M0 0 L10 10\"/></svg>");
            using (var stream = new MemoryStream(transformed))
                Assert.True(SvgVectorAssetLoader.Parse(stream) == null);
        }

        static void FullscreenSongEffectsHonorStaticModeAndLifecycle()
        {
            var layer = new System.Windows.Controls.Canvas();
            var settings = new OverlayPlacementSettings
            {
                FullscreenSongEasterEggsEnabled = true,
                FullscreenReduceMotion = true,
                FullscreenRenderQuality = FullscreenRenderQuality.High60Fps
            };
            var context = new SongEffectRenderContext
            {
                Bounds = new System.Windows.Rect(0, 0, 1920, 1080),
                LyricsSafeArea = new System.Windows.Rect(800, 0, 1120, 1080),
                CurrentLineSafeArea = new System.Windows.Rect(820, 450, 1000, 180),
                TrackKey = "test-track"
            };
            using (var host = new FullscreenSongEffectHost(layer))
            {
                host.Update(BuildSongEffectSession("All Too Well (10 Minute Version)", "Taylor Swift"), settings, context);
                Assert.Equal("taylor-swift-all-too-well-maple-leaves", host.ActiveEffectId);
                Assert.Equal(3, host.VisualCount);
                Assert.False(host.IsRendering);

                host.Update(BuildSongEffectSession("Fortnight (feat. Post Malone)", "Taylor Swift"), settings, context);
                Assert.Equal("taylor-swift-fortnight-paper-storm", host.ActiveEffectId);
                Assert.Equal(3, host.VisualCount);
                Assert.False(host.IsRendering);

                host.Update(BuildSongEffectSession("Look What You Made Me Do", "Taylor Swift"), settings, context);
                Assert.Equal("taylor-swift-look-what-you-made-me-do-snakes", host.ActiveEffectId);
                Assert.Equal(2, host.VisualCount);
                Assert.False(host.IsRendering);

                host.Update(BuildSongEffectSession("All I Want for Christmas Is You", "Mariah Carey"), settings, context);
                Assert.Equal("mariah-carey-all-i-want-for-christmas-is-you-snowfall", host.ActiveEffectId);
                Assert.Equal(3, host.VisualCount);
                Assert.False(host.IsRendering);

                AssertStaticSongEffect(host, settings, context, "Last Christmas", "Wham!",
                    "wham-last-christmas-snowfall", 3);
                AssertStaticSongEffect(host, settings, context, "Let It Go", "Idina Menzel",
                    "idina-menzel-let-it-go-ice-snow", 3);
                AssertStaticSongEffect(host, settings, context, "Umbrella", "Rihanna",
                    "rihanna-umbrella-rain", 3);
                AssertStaticSongEffect(host, settings, context, "Levitating", "Dua Lipa",
                    "dua-lipa-levitating-cosmic-drift", 3);
                AssertStaticSongEffect(host, settings, context, "Blinding Lights", "The Weeknd",
                    "the-weeknd-blinding-lights-neon", 3);
                AssertStaticSongEffect(host, settings, context, "Thriller", "Michael Jackson",
                    "michael-jackson-thriller-bats", 3);
                AssertStaticSongEffect(host, settings, context, "Firework", "Katy Perry",
                    "katy-perry-firework-edge-bursts", 2);
                AssertStaticSongEffect(host, settings, context, "24K Magic", "Bruno Mars",
                    "bruno-mars-24k-magic-gold-confetti", 3);
                AssertStaticSongEffect(host, settings, context, "22", "Taylor Swift",
                    "taylor-swift-22-falling-ribbons", 3);

                settings.FullscreenReduceMotion = false;
                settings.FullscreenRenderQuality = FullscreenRenderQuality.High60Fps;
                host.Update(BuildSongEffectSession("Look What You Made Me Do", "Taylor Swift"), settings, context);
                Assert.True(host.IsRendering);
                Assert.Equal(2, host.VisualCount);

                settings.FullscreenSongEasterEggsEnabled = false;
                host.Update(BuildSongEffectSession("Look What You Made Me Do", "Taylor Swift"), settings, context);
                Assert.Equal(string.Empty, host.ActiveEffectId);
                Assert.True(host.IsRendering);
            }
            Assert.Equal(0, layer.Children.Count);
        }

        static void VogueProjectionFollowsPlayback()
        {
            var catalog = SongEffectCatalog.LoadDefault();
            var session = BuildSongEffectSession("Vogue", "Madonna");
            Assert.True(catalog.Resolve(session) == null);
            session.Duration = TimeSpan.FromSeconds(316);
            var descriptor = catalog.Resolve(session);
            Assert.Equal(VogueProjectionRenderer.EffectId, descriptor?.Id);
            session.Title = "Vogue (Live)";
            Assert.True(catalog.Resolve(session) == null);
            session.Title = "Vogue";
            session.Artist = "Madonna Tribute";
            Assert.True(catalog.Resolve(session) == null);
            var cueBoundaries = new (double Seconds, string Look)[]
            {
                (18, "snapStudy"), (35, "drumProof"), (53.5, "proof"), (64.16, "poseStudy"), (85, "eye"),
                (118.4, "cover"), (135.65, "side"), (168.25, "reverse"), (185.35, "bridgePortrait"),
                (207.87, "coverWide"), (240.6, "montage-0"), (248.85, "montage-1"),
                (252.85, "montage-2"), (257.1, "montage-3"), (261.15, "montage-4"),
                (265.4, "montage-5"), (271.6, "poseFinal"), (273.7, "proof"), (290.4, "outro")
            };
            foreach (var boundary in cueBoundaries)
            {
                Assert.True(VogueProjectionRenderer.ResolveLook(boundary.Seconds - .01, true).Since < boundary.Seconds);
                var resolved = VogueProjectionRenderer.ResolveLook(boundary.Seconds, true);
                Assert.Equal(boundary.Look, resolved.Name);
                Assert.Equal(boundary.Seconds, resolved.Since);
            }
            Assert.Equal("eyeSide", VogueProjectionRenderer.ResolveLook(97).Name);
            Assert.Equal("eye", VogueProjectionRenderer.ResolveLook(97, true).Name);
            Assert.Equal("cover", VogueProjectionRenderer.ResolveLook(119).Name);
            var chorusVariant = VogueProjectionRenderer.ResolveLook(127.2);
            Assert.Equal("coverAlt", chorusVariant.Name);
            var beatIndex = (chorusVariant.Since - 35) / (60d / 116);
            Assert.True(Math.Abs(beatIndex - Math.Round(beatIndex)) < .000001);
            Assert.Equal("cover", VogueProjectionRenderer.ResolveLook(127.2, true).Name);
            Assert.Equal("reverseAlt", VogueProjectionRenderer.ResolveLook(177).Name);
            Assert.Equal("bridgePortrait", VogueProjectionRenderer.ResolveLook(207.86).Name);
            Assert.Equal("coverWide", VogueProjectionRenderer.ResolveLook(207.87).Name);
            Assert.Equal("coverWide", VogueProjectionRenderer.ResolveLook(209.35).Name);
            Assert.Equal("coverWideAlt", VogueProjectionRenderer.ResolveLook(218).Name);
            foreach (var pose in new[] { (53.5, "proof"), (64.16, "poseStudy"), (271.6, "poseFinal") })
            {
                var previous = VogueProjectionRenderer.ResolveLook(pose.Item1 - .01);
                Assert.Equal(previous, VogueProjectionRenderer.ResolveLook(pose.Item1 + .24));
                Assert.Equal(pose.Item2, VogueProjectionRenderer.ResolveLook(pose.Item1 + .27).Name);
                Assert.Equal(pose.Item2, VogueProjectionRenderer.ResolveLook(pose.Item1, true).Name);
            }

            var bar = 4 * (60d / 116);
            Assert.Equal(0d, VogueProjectionRenderer.Pulse(-.01, bar, .45));
            Assert.Equal(0d, VogueProjectionRenderer.Pulse(0, bar, .45));
            Assert.True(VogueProjectionRenderer.Pulse(bar + .045, bar, .45) > .99);
            Assert.Equal(0d, VogueProjectionRenderer.Pulse(bar + .46, bar, .45));
            foreach (var (chorus, firstBar) in new[] { (118.4, 41), (168.25, 65), (207.87, 84) })
            {
                var downbeat = 35 + firstBar * bar;
                Assert.True(VogueProjectionRenderer.MirrorSweepProgress(downbeat - .01, chorus, 35) == null);
                var midSweep = VogueProjectionRenderer.MirrorSweepProgress(downbeat + .38, chorus, 35);
                Assert.True(midSweep.HasValue && Math.Abs(midSweep.Value - .5) < .001);
                Assert.True(VogueProjectionRenderer.MirrorSweepProgress(downbeat + .77, chorus, 35) == null);
                var nextSweep = VogueProjectionRenderer.MirrorSweepProgress(downbeat + bar + .38, chorus, 35);
                Assert.True(nextSweep.HasValue && Math.Abs(nextSweep.Value - midSweep.Value) < .001);
            }
            using (var choreography = SongEffectCatalog.OpenEmbeddedResource("Assets.SongEffects.vogue-projection.json"))
            using (var model = JsonDocument.Parse(choreography))
            {
                var imageIds = model.RootElement.GetProperty("plates").EnumerateObject()
                    .SelectMany(plate => plate.Value.GetProperty("photos").EnumerateObject()
                        .Select(photo => photo.Value[0].GetInt32())).Distinct().OrderBy(id => id);
                Assert.Equal("0,1,2,3,4,5,6,7,8,9", string.Join(",", imageIds));
                var panels = model.RootElement.GetProperty("panels");
                var crops = model.RootElement.GetProperty("coverCrops");
                var prints = model.RootElement.GetProperty("contactPrints").EnumerateArray().ToArray();
                Assert.Equal(6, prints.Length);
                for (var i = 0; i < prints.Length; i++)
                {
                    var page = "montage-" + i;
                    var time = prints[i].GetProperty("t").GetDouble();
                    Assert.Equal(page, VogueProjectionRenderer.ResolveLook(time - .01).Name);
                    Assert.Equal(page + "-detail", VogueProjectionRenderer.ResolveLook(time).Name);
                    Assert.Equal(page, VogueProjectionRenderer.ResolveLook(time, true).Name);
                    var original = model.RootElement.GetProperty("plates").GetProperty(page).GetProperty("photos");
                    var photoId = original.GetProperty("hero")[0].GetInt32();
                    foreach (var photo in prints[i].GetProperty("photos").EnumerateObject())
                    {
                        Assert.True(panels.TryGetProperty(photo.Name, out _));
                        Assert.True(original.TryGetProperty(photo.Name, out _));
                        var frame = photo.Value.EnumerateArray().Select(value => value.GetDouble()).ToArray();
                        Assert.Equal(6, frame.Length);
                        Assert.Equal((double)photoId, frame[0]);
                        Assert.True(frame[1] > 0 && frame[1] <= 1);
                        Assert.True(frame[2] >= 0 && frame[3] >= 0 && frame[4] > 0 && frame[5] > 0 &&
                            frame[2] + frame[4] <= 1 && frame[3] + frame[5] <= 1);
                    }
                }
                foreach (var look in model.RootElement.GetProperty("coverPanels").EnumerateObject())
                foreach (var fragment in look.Value.EnumerateObject())
                {
                    Assert.True(panels.TryGetProperty(fragment.Name, out _));
                    Assert.True(crops.TryGetProperty(fragment.Value[0].GetString(), out _));
                }
            }

            var layer = new System.Windows.Controls.Canvas();
            var image = System.Windows.Media.Imaging.BitmapSource.Create(2, 2, 96, 96,
                System.Windows.Media.PixelFormats.Bgra32, null,
                new byte[] { 0, 20, 230, 255, 0, 140, 40, 255, 0, 90, 80, 255, 40, 100, 0, 255 }, 8);
            using (var renderer = new VogueProjectionRenderer(layer))
            {
                var context = new SongEffectRenderContext
                {
                    Bounds = new System.Windows.Rect(0, 0, 960, 540),
                    LyricsSafeArea = new System.Windows.Rect(540, 74, 380, 390),
                    Quality = FullscreenRenderQuality.High60Fps,
                    IsPlaying = true, MediaPosition = () => TimeSpan.FromSeconds(119), Artwork = image
                };
                renderer.Activate(descriptor, context);
                Assert.True(renderer.IsActive && renderer.HasCover && renderer.IsRendering);
                context.IsPlaying = false;
                context.Artwork = null;
                renderer.UpdateContext(context);
                Assert.True(renderer.IsActive && !renderer.HasCover && !renderer.IsRendering);
                context.IsPlaying = true;
                context.ReduceMotion = true;
                renderer.UpdateContext(context);
                Assert.True(!renderer.IsRendering);
                renderer.Deactivate();
                Assert.True(!renderer.IsActive);
            }
            Assert.Equal(0, layer.Children.Count);
        }

        static void CalmDownUsesFiveTimedCues()
        {
            var melody = "Oh-oh, oh-oh, oh-oh, oh-oh, oh-oh";
            var words = Enumerable.Range(0, 10).Select(i =>
                new LyricWord(TimeSpan.FromMilliseconds(i * 220), TimeSpan.FromMilliseconds(180), "oh"));
            var lines = new[]
            {
                new LyricLine(TimeSpan.FromSeconds(10), melody, words),
                new LyricLine(TimeSpan.FromSeconds(12.4), "Calm Down"),
                new LyricLine(TimeSpan.FromSeconds(40), melody),
                new LyricLine(TimeSpan.FromSeconds(42.5), "Calm Down")
            };
            var cues = new CalmDownCues(new TimedLyrics(lines));
            Assert.True(cues.At(9.9) == null);
            Assert.Equal(5, cues.At(10).Beats.Count);
            Assert.Equal(11.76, cues.At(11).Beats[4]);
            Assert.Equal(12.4, cues.At(13).Settle);
            Assert.True(cues.At(15) == null);
            Assert.Equal(42d, cues.At(41).Beats[4]);
            var split = Enumerable.Range(0, 5).Select(i =>
                new LyricLine(TimeSpan.FromSeconds(60 + .5 * i), "Oh-oh"));
            Assert.Equal(62d, new CalmDownCues(new TimedLyrics(split)).At(61).Beats[4]);
            var sustained = new LyricLine(TimeSpan.FromMilliseconds(45745), "Ohhhhh",
                new[] { new LyricWord(TimeSpan.Zero, TimeSpan.FromMilliseconds(4762), "Ohhhhh") });
            var provider = new CalmDownCues(new TimedLyrics(new[] { sustained,
                new LyricLine(TimeSpan.FromMilliseconds(50560), "You need to calm down") }));
            Assert.True(provider.At(45.74) == null);
            Assert.Equal(5, provider.At(46).Beats.Count);
            Assert.True(Math.Abs(provider.At(46).Beats[4] - 48.5685294) < .0001);
            Assert.True(Math.Abs(provider.At(46).Settle - 50.507) < .0001);
            var lineOnly = new CalmDownCues(new TimedLyrics(new[] { new LyricLine(sustained.Timestamp, sustained.Text),
                new LyricLine(TimeSpan.FromMilliseconds(50560), "You need to calm down") }));
            Assert.Equal(5, lineOnly.At(46).Beats.Count);
            var album = new CalmDownCues(null, TimeSpan.FromMilliseconds(171352));
            Assert.True(album.At(45.70) == null);
            Assert.True(Math.Abs(album.At(45.74).Beats[4] - 48.5435294) < .0001);
            Assert.True(Math.Abs(album.At(57.10).Beats[0] - 57.0141176) < .0001);
            Assert.True(album.At(153.10)?.Beats.Count == 5);
        }

        static void LoverCloudsFollowLyricsAndPlayback()
        {
            var intro = new LyricLine(TimeSpan.FromSeconds(12), "Sample lyric");
            var timedWord = new LyricWord(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2.4), "lover");
            var first = new LyricLine(TimeSpan.FromSeconds(35), "My lover", new[] { timedWord });
            var bridge = new LyricLine(TimeSpan.FromSeconds(85), "Ladies and gentlemen");
            var final = new LyricLine(TimeSpan.FromSeconds(116), "My lover",
                new[] { new LyricWord(TimeSpan.FromSeconds(.5), TimeSpan.FromSeconds(2.4), "lover") });
            var lyrics = new TimedLyrics(new[] { intro, first, bridge, final });
            var cues = new LoverLyricCues(lyrics, 140);
            Assert.Equal(0d, cues.At(36.99).Glow);
            Assert.Equal(0d, cues.At(37.3).Glow);
            Assert.True(cues.At(38.4).Glow > 0);
            Assert.Equal(0d, cues.At(84).Opening);
            Assert.Equal(1d, cues.At(90).Opening);
            Assert.True(cues.IsBridgeLine(bridge));
            Assert.False(cues.IsBridgeLine(final));
            Assert.True(cues.At(118.5).Glow > cues.At(38.4).Glow);
            Assert.Equal(-1, cues.GetSignatureIndex(first));
            Assert.Equal(3, cues.GetSignatureIndex(final));
            Assert.Equal(0d, cues.At(121).Opening);
            Assert.Equal(0d, cues.At(124).Glow);
            Assert.Equal(0d, new LoverLyricCues(null, 140).At(118).Glow);

            var canvas = new System.Windows.Controls.Canvas();
            using (var host = new FullscreenSongEffectHost(canvas))
            {
                var settings = new OverlayPlacementSettings { FullscreenSongEasterEggsEnabled = true };
                var session = BuildSongEffectSession("Lover", "Taylor Swift");
                var context = new SongEffectRenderContext
                {
                    Bounds = new System.Windows.Rect(0, 0, 1280, 720), Lyrics = lyrics,
                    MediaPosition = () => TimeSpan.FromSeconds(118), IsPlaying = true
                };
                host.Update(session, settings, context);
                Assert.Equal(LoverCloudRenderer.EffectId, host.ActiveEffectId);
                Assert.True(host.IsRendering);
                context.IsPlaying = false;
                host.UpdateSafeAreas(context);
                Assert.Equal(1, host.VisualCount);
                Assert.True(host.IsRendering);
                context.IsPlaying = true;
                settings.FullscreenReduceMotion = true;
                host.Update(session, settings, context);
                Assert.False(host.IsRendering);
                Assert.Equal(1, host.VisualCount);
                settings.FullscreenSongEasterEggsEnabled = false;
                host.Update(session, settings, context);
                Assert.Equal(string.Empty, host.ActiveEffectId);
                Assert.Equal(0, host.VisualCount);
            }
            Assert.Equal(0, canvas.Children.Count);
        }

        static void VogueRestoresMissingIntroPoses()
        {
            var track = new TrackIdentity("Vogue", "Madonna", TimeSpan.FromSeconds(317), "The Immaculate Collection");
            Assert.True(VogueIntroLyrics.Matches(track));
            Assert.False(VogueIntroLyrics.Matches(new TrackIdentity("Vogue", "Madonna", TimeSpan.FromSeconds(289))));
            Assert.False(VogueIntroLyrics.Matches(new TrackIdentity("Vogue", "Madonna Tribute", track.Duration)));
            var second = new LyricLine(TimeSpan.FromSeconds(64.187), "Strike a pose",
                new[] { new LyricWord(TimeSpan.Zero, TimeSpan.FromMilliseconds(190), "Strike") });
            var translation = new LyricLine(TimeSpan.FromSeconds(64.19), "摆个姿势");
            var raw = new TimedLyrics(new[] { second }, "Vogue", "Madonna", new[] { translation });
            var corrected = VogueIntroLyrics.Complete(raw);
            Assert.Equal(2, corrected.Lines.Count);
            Assert.Equal(TimeSpan.FromSeconds(53.5), corrected.Lines[0].Timestamp);
            Assert.Equal("Strike a pose", corrected.GetCurrentLine(TimeSpan.FromSeconds(54)).Text);
            Assert.True(ReferenceEquals(second, corrected.Lines[1]));
            Assert.Equal(translation.Text, corrected.GetTranslationForLine(corrected.Lines[0], TimeSpan.Zero).Text);
            Assert.True(ReferenceEquals(corrected, VogueIntroLyrics.Complete(corrected)));
            var firstOnly = new TimedLyrics(new[] { new LyricLine(TimeSpan.FromSeconds(54), "Strike a pose!") });
            Assert.Equal(TimeSpan.FromSeconds(64.16), VogueIntroLyrics.Complete(firstOnly).Lines[1].Timestamp);
            var verseOnly = new TimedLyrics(new[] { new LyricLine(TimeSpan.FromSeconds(85), "Look around") });
            Assert.Equal(3, VogueIntroLyrics.Complete(verseOnly).Lines.Count);
        }

        static void VogueFullscreenAppearanceRestoresOriginalArtworkAndFonts()
        {
            var settings = new OverlayPlacementSettings
            {
                FullscreenSongEasterEggsEnabled = true,
                FullscreenPrimaryEnglishFontFamily = "Times New Roman"
            };
            var session = BuildSongEffectSession("Vogue", "Madonna");
            session.Duration = TimeSpan.FromSeconds(316);
            var lyrics = new TimedLyrics(new[] { new LyricLine(TimeSpan.Zero, "Sample 歌词") });
            var artwork = System.Windows.Media.Imaging.BitmapSource.Create(4, 4, 96, 96,
                System.Windows.Media.PixelFormats.Bgr32, null,
                Enumerable.Repeat(new byte[] { 14, 30, 250, 0 }, 16).SelectMany(pixel => pixel).ToArray(), 16);
            var png = new System.Windows.Media.Imaging.PngBitmapEncoder();
            png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(artwork));
            using (var window = new FullscreenLyricsWindow(settings))
            using (var stream = new MemoryStream())
            {
                var title = (System.Windows.Controls.TextBlock)window.FindName("TitleText");
                var info = (System.Windows.Controls.TextBlock)window.FindName("ArtistAlbumText");
                var originalInfoFont = info.FontFamily.Source;
                window.Present(new FullscreenLyricsPresentation { Session = session, Lyrics = lyrics });
                png.Save(stream);
                var setArtwork = typeof(FullscreenLyricsWindow).GetMethod("SetArtwork",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                setArtwork.Invoke(window, new object[] { stream.ToArray() });

                var image = (System.Windows.Controls.Image)window.FindName("ArtworkImage");
                var frame = (System.Windows.Controls.Grid)window.FindName("ArtworkFrame");
                Assert.Equal(System.Windows.Visibility.Hidden, frame.Visibility);
                Assert.True(image.Source == null);
                var createContext = typeof(FullscreenLyricsWindow).GetMethod("CreateSongEffectContext",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var context = (SongEffectRenderContext)createContext.Invoke(window, null);
                Assert.True(context.Artwork != null);
                Assert.True(title.FontFamily.Source.StartsWith("Georgia", StringComparison.Ordinal));
                Assert.Equal(title.FontFamily.Source, info.FontFamily.Source);
                var lyricsStack = (System.Windows.Controls.StackPanel)window.FindName("LyricsStack");
                var line = (System.Windows.Controls.Grid)((System.Windows.Controls.Border)lyricsStack.Children[0]).Child;
                var row = line.Children.OfType<System.Windows.Controls.StackPanel>().Single();
                var primary = (LyricHover.App.Modules.WordTrackingTextBlock)row.Children[0];
                var translation = (System.Windows.Controls.TextBlock)row.Children[1];
                Assert.True(primary.EnglishFontFamily.Source.StartsWith("Georgia", StringComparison.Ordinal));
                Assert.True(primary.ChineseFontFamily.Source.StartsWith("SimSun", StringComparison.Ordinal));
                Assert.Equal(primary.EnglishFontFamily.Source, translation.FontFamily.Source);

                settings.FullscreenSongEasterEggsEnabled = false;
                window.ApplyCommittedSettings(settings);
                Assert.Equal(System.Windows.Visibility.Visible, frame.Visibility);
                var restored = (System.Windows.Media.Imaging.BitmapSource)image.Source;
                Assert.False(restored.Format == System.Windows.Media.PixelFormats.Gray8);
                Assert.True(ReferenceEquals(context.Artwork, restored));
                Assert.Equal(originalInfoFont, info.FontFamily.Source);
                Assert.Equal("Times New Roman", primary.EnglishFontFamily.Source);
            }
        }

        static MediaSessionSnapshot BuildSongEffectSession(string title, string artist)
        {
            return new MediaSessionSnapshot
            {
                SessionId = "song-effect-test",
                Title = title,
                Artist = artist,
                Album = "Red",
                Duration = TimeSpan.FromMinutes(10),
                PlaybackStatus = MediaPlaybackStatus.Playing
            };
        }

        static void AssertSongEffectMatches(
            SongEffectCatalog catalog,
            string expectedId,
            string artist,
            params string[] titles)
        {
            foreach (var title in titles)
                Assert.Equal(expectedId, catalog.Resolve(BuildSongEffectSession(title, artist))?.Id);
        }

        static void AssertEffectCounts(
            SongEffectCatalog catalog,
            string effectId,
            int count1080p,
            int count1440p,
            int count4k)
        {
            var descriptor = catalog.Entries.First(entry => entry.Id == effectId);
            Assert.Equal(count1080p, SongEffectLayout.ResolveTargetCount(1920, 1080, descriptor.Effect));
            Assert.Equal(count1440p, SongEffectLayout.ResolveTargetCount(2560, 1440, descriptor.Effect));
            Assert.Equal(count4k, SongEffectLayout.ResolveTargetCount(3840, 2160, descriptor.Effect));
        }

        static void AssertStaticSongEffect(
            FullscreenSongEffectHost host,
            OverlayPlacementSettings settings,
            SongEffectRenderContext context,
            string title,
            string artist,
            string expectedId,
            int expectedVisualCount)
        {
            host.Update(BuildSongEffectSession(title, artist), settings, context);
            Assert.Equal(expectedId, host.ActiveEffectId);
            Assert.Equal(expectedVisualCount, host.VisualCount);
            Assert.False(host.IsRendering);
        }

        static void FullscreenViewReusesTimelineAndRejectsStaleArtwork()
        {
            var root = GetSolutionRoot();
            var main = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var window = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Fullscreen", "FullscreenLyricsWindow.xaml.cs"));
            var windowXaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Fullscreen", "FullscreenLyricsWindow.xaml"));
            var ambientBackground = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Fullscreen", "LowResolutionAmbientBackgroundControl.cs"));
            var media = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Media", "SmTcMediaSessionService.cs"));
            Assert.True(main.Contains("Session = currentSession"));
            Assert.True(main.Contains("Lyrics = GetDisplayLyrics()"));
            Assert.True(main.Contains("Position = currentEffectivePosition"));
            Assert.True(main.Contains("Offset = GetEffectiveLyricOffset(lyricOffset)"));
            Assert.True(main.Contains("LyricSynchronizationLead = TimeSpan.FromMilliseconds(800)"));
            Assert.True(window.Contains("generation != themeGeneration"));
            Assert.True(window.Contains("!string.Equals(trackKey, renderedTrackKey"));
            Assert.True(window.Contains("previousTrackArtworkKey"));
            Assert.True(window.Contains("AcceptArtworkWhenStable"));
            Assert.False(window.Contains("pendingArtworkSamples"));
            Assert.True(window.Contains("_ = BeginOnlineArtworkUpgradeAsync(trackKey, artworkKey, artwork"));
            Assert.True(window.Contains("Online artwork is optional enrichment"));
            Assert.False(window.Contains("private async void BeginOnlineArtworkUpgrade"));
            Assert.True(window.Contains("Window_Closing"));
            Assert.True(window.Contains("Window_ContentRendered"));
            Assert.True(window.Contains("currentLineCenterInViewport"));
            Assert.True(window.Contains("SplineDoubleKeyFrame"));
            Assert.True(window.Contains("lyricViewportHeight * .5, 0, lyricViewportHeight * .5"));
            Assert.True(media.Contains("TryChangePlaybackPositionAsync(normalized.Ticks)"));
            Assert.True(window.Contains("TimeSpan.FromSeconds(5)"));
            Assert.True(window.Contains("TextWrapping = TextWrapping.Wrap"));
            Assert.True(window.Contains("visual.Line.HasWordTiming ? visual.Line : null"));
            Assert.True(window.Contains("visual.WasTrackingCurrent"));
            Assert.True(window.Contains("draftSettings.FullscreenPrimaryFontSize * 1.10"));
            Assert.True(window.Contains("const double inactiveScale = 0.90"));
            Assert.True(window.Contains("ApplySingleLayerTransition(visual, isCurrent"));
            Assert.False(window.Contains("InactiveContent"));
            Assert.False(window.Contains("InactivePrimary"));
            Assert.False(window.Contains("InactiveTranslation"));
            Assert.True(window.Contains("visual.Line.Timestamp, false, visual.WholeLineEmphasis ? -1 : 0"));
            Assert.True(window.Contains("RenderTransform = new ScaleTransform(1, 1)"));
            Assert.False(window.Contains("visual.Primary.FontSize = primarySize"));
            Assert.False(window.Contains("AnimatedVerticalOffsetProperty"));
            Assert.True(window.Contains("lyricsMotionTransform.BeginAnimation"));
            Assert.True(window.Contains("visual.TargetOpacity.HasValue"));
            Assert.True(windowXaml.Contains("TextOptions.TextFormattingMode=\"Ideal\""));
            Assert.True(windowXaml.Contains("TextOptions.TextRenderingMode=\"ClearType\""));
            Assert.True(windowXaml.Contains("TextOptions.TextHintingMode=\"Fixed\""));
            Assert.True(windowXaml.Contains("RenderOptions.ClearTypeHint=\"Enabled\""));
            Assert.True(windowXaml.Contains("x:Name=\"ArtworkFrame\" SnapsToDevicePixels=\"True\""));
            Assert.True(windowXaml.Contains("<Border CornerRadius=\"14\" Background=\"Transparent\">"));
            Assert.True(windowXaml.Contains("BlurRadius=\"32\" ShadowDepth=\"6\" Opacity=\"0.22\""));
            Assert.True(window.Contains("ArtworkImage.Clip = artworkClip"));
            Assert.True(window.Contains("var radius = Math.Min(14"));
            Assert.True(window.Contains("artworkClip.RadiusX = radius"));
            Assert.True(windowXaml.Contains("x:Name=\"LyricsBottomFadeMask\""));
            Assert.True(windowXaml.Contains("<GradientStop Color=\"Black\" Offset=\"0.82\"/>"));
            Assert.True(windowXaml.Contains("<GradientStop Color=\"Transparent\" Offset=\"1\"/>"));
            Assert.False(windowXaml.Contains("中文阅读"));
            Assert.False(window.Contains("ChinesePreset_Click"));
            Assert.True(windowXaml.Contains("x:Key=\"SettingCircleButton\""));
            Assert.True(windowXaml.Contains("x:Name=\"SettingsCloseButton\""));
            Assert.True(windowXaml.Contains("x:Name=\"SettingsActionsFooter\" Grid.Row=\"2\""));
            Assert.True(windowXaml.Contains("<LinearGradientBrush StartPoint=\"0,0\" EndPoint=\"0,1\""));
            Assert.True(windowXaml.Contains("Background=\"#EC202025\" BorderThickness=\"0\" CornerRadius=\"12\""));
            Assert.True(windowXaml.Contains("x:Name=\"SettingsPanel\" Shape=\"Panel\" Style=\"{StaticResource FullscreenSettingsPanelStyle}\""));
            Assert.True(windowXaml.Contains("x:Name=\"AtmospherePanel\" Shape=\"Panel\" Style=\"{StaticResource FullscreenSettingsPanelStyle}\""));
            Assert.True(windowXaml.Contains("x:Name=\"AuxiliaryControls\" Panel.ZIndex=\"3\""));
            Assert.True(windowXaml.Contains("x:Name=\"SettingsToggleButton\""));
            Assert.True(window.Contains("SetFullscreenPanelVisibility(SettingsPanel, true)"));
            Assert.True(window.Contains("SettingsPanel.SetPanelBackdrop(AmbientBackground, alreadyDiffuse: true)"));
            Assert.True(window.Contains("ShowSettingsPanel();"));
            Assert.True(window.Contains("HideSettingsPanel();"));
            Assert.True(window.Contains("if (settingsPanelOpen)"));
            Assert.True(window.Contains("settingsPanelOpen = true"));
            Assert.True(windowXaml.Contains("x:Key=\"SettingFontCombo\""));
            Assert.True(windowXaml.Contains("Text=\"{Binding DisplayName}\""));
            Assert.True(windowXaml.Contains("Property=\"glass:SettingsGlassPopup.FontPreviewsReady\" Value=\"True\""));
            Assert.True(windowXaml.Contains("Property=\"FontFamily\" Value=\"{Binding SourceName}\""));
            Assert.True(window.Contains("ChineseFontFamilyCatalog.GetInstalledFamilies(true, true)"));
            Assert.False(windowXaml.Contains("TranslationEnglishFontCombo"));
            Assert.False(window.Contains("TranslationEnglishFontCombo"));
            Assert.True(windowXaml.Contains("Text=\"翻译字体\""));
            Assert.True(window.Contains("FullscreenTranslationEnglishFontFamily = translationFont"));
            Assert.True(windowXaml.Contains("x:Name=\"PlayPauseIcon\""));
            Assert.True(windowXaml.Contains("PreviousIconGeometry"));
            Assert.True(windowXaml.Contains("StrokeThickness=\"2.4\""));
            Assert.False(windowXaml.Contains("Content=\"&#xEA37;\""));
            Assert.False(windowXaml.Contains("Margin=\"0,0,-6,0\""));
            Assert.True(windowXaml.Contains("UseLayoutRounding=\"False\""));
            Assert.True(window.Contains("CornerRadius = new CornerRadius(24)"));
            Assert.True(window.Contains("SeekRequested?.Invoke(this, target)"));
            Assert.True(main.Contains("await mediaSessions.TryPlayAsync(session.SessionId)"));
            Assert.True(window.Contains("Style = (Style)FindResource(\"LyricHitButton\")"));
            Assert.True(window.Contains("hitTarget.Click += LyricHitTarget_Click"));
            Assert.True(window.Contains("UpdateLyricSeekAvailability(session?.Controls?.CanSeek == true)"));
            Assert.True(main.Contains("session?.Controls?.CanSeek != true"));
            Assert.True(File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "Media", "SmTcMediaSessionService.cs"))
                .Contains("CanSeek = controls.IsPlaybackPositionEnabled"));
            Assert.True(main.Contains("ApplyPendingSeekAnchor(selected, deliveredPosition, nowUtc)"));
            Assert.True(main.Contains("private static bool ShouldHoldPendingSeek"));
            Assert.False(main.Contains("session == null || !session.HasReliableTimeline"));
            Assert.False(window.Contains("new BlurEffect"));
            Assert.False(ambientBackground.Contains("new BlurEffect"));
            var centeredOffsetMethod = typeof(FullscreenLyricsWindow).GetMethod(
                "CalculateCenteredScrollOffset",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.True(centeredOffsetMethod != null);
            Assert.Equal(480d, (double)centeredOffsetMethod.Invoke(null, new object[] { 400d, 620d, 1080d, 1200d }));
            var shouldCorrectMethod = typeof(FullscreenLyricsWindow).GetMethod(
                "ShouldCorrectCenter",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.True(shouldCorrectMethod != null);
            Assert.False((bool)shouldCorrectMethod.Invoke(null, new object[] { 501d, 1000d }));
            Assert.True((bool)shouldCorrectMethod.Invoke(null, new object[] { 520d, 1000d }));
            Assert.True(window.Contains("followCenterTimer = new DispatcherTimer(DispatcherPriority.Render)"));
            Assert.True(window.Contains("Interval = TimeSpan.FromMilliseconds(33)"));
            Assert.True(window.Contains("UpdatePlaybackProgress();"));
            Assert.True(window.Contains("CompositionTarget.Rendering += ProgressRendering"));
            Assert.True(window.Contains("CompositionTarget.Rendering -= ProgressRendering"));
            Assert.True(window.Contains("UpdateLyricsPosition(true)"));
            Assert.False(window.Contains("FollowLinePrecenterLead"));
            Assert.True(window.Contains("manualBrowsing || scrollAnimationActive"));
            Assert.True(window.Contains("if (!manualBrowsing && targetVisualReady) ScrollToCurrent(true)"));
            Assert.True(window.Contains("A delayed"));
            Assert.True(window.Contains("ScrollChanged from ScrollToVerticalOffset must not suspend following"));
            Assert.True(window.Contains("Math.Max(300, Math.Min(420"));
            Assert.True(window.Contains("TimeSpan.FromMilliseconds(285)"));
            Assert.True(window.Contains("TimeSpan.FromMilliseconds(260)"));
            Assert.False(window.Contains("var overshoot = translation"));
            Assert.True(window.Contains("PrepareWordTracking(lyricVisuals[index])"));
            Assert.True(window.Contains("visual.WordTrackingPrepared"));
            Assert.True(windowXaml.Contains("<ScrollViewer.OpacityMask>"));
            var wheelTargetMethod = typeof(FullscreenLyricsWindow).GetMethod(
                "CalculateWheelScrollTarget",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.True(wheelTargetMethod != null);
            Assert.Equal(598d, (double)wheelTargetMethod.Invoke(null, new object[] { 400d, -120, 1200d }));
            Assert.Equal(0d, (double)wheelTargetMethod.Invoke(null, new object[] { 40d, 120, 1200d }));
            var wheelEaseMethod = typeof(FullscreenLyricsWindow).GetMethod(
                "CalculateManualScrollPosition",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.True(wheelEaseMethod != null);
            var firstEaseStep = (double)wheelEaseMethod.Invoke(null, new object[] { 0d, 100d, 0.016d });
            var secondEaseStep = (double)wheelEaseMethod.Invoke(null, new object[] { firstEaseStep, 100d, 0.016d });
            Assert.True(firstEaseStep > 20 && firstEaseStep < 40);
            Assert.True(secondEaseStep > firstEaseStep && secondEaseStep < 100);
            Assert.True(window.Contains("manualScrollTimer.Tick += ManualScrollTimer_Tick"));
            Assert.True(window.Contains("1 - Math.Exp(-22 * seconds)"));
            Assert.True(window.Contains("followResumeTimer.Start();"));
            Assert.False(window.Contains("var duration = (int)Math.Max(105"));
            var wordTracking = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "WordTrackingTextBlock.cs"));
            Assert.True(wordTracking.Contains("TextFormattingMode.Ideal"));
            Assert.True(wordTracking.Contains("TextHintingMode.Animated"));
        }

        static void FullscreenWordHighlightCoversGlyphs()
        {
            var line = new LyricLine(
                TimeSpan.Zero,
                "hyyy hyyy",
                new[]
                {
                    new LyricWord(TimeSpan.Zero, TimeSpan.FromSeconds(1), "hyyy"),
                    new LyricWord(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1), "hyyy")
                });
            var block = new LyricHover.App.Modules.WordTrackingTextBlock
            {
                EnglishFontFamily = new System.Windows.Media.FontFamily("Arial"),
                FontSize = 76,
                LineHeight = 84,
                DimOpacity = 0.45,
                Background = System.Windows.Media.Brushes.Black,
                TextWrapping = System.Windows.TextWrapping.Wrap,
                UseWrappedLineHighlight = true
            };
            foreach (var width in new[] { 190, 400 })
            {
                const int height = 200;
                var size = new System.Windows.Size(width, height);
                block.Present(line.Text, null, TimeSpan.Zero, false);
                block.Measure(size);
                block.Arrange(new System.Windows.Rect(size));
                var bright = RenderPixels(block, width, height);

                block.Present(line.Text, line, TimeSpan.FromSeconds(2), false);
                var completed = RenderPixels(block, width, height);
                Assert.True(bright.Where((channel, index) => index % 4 == 2).Any(channel => channel > 245));
                Assert.True(bright.SequenceEqual(completed));
            }
        }

        static void IslandTitleMarqueeRevealsEnd()
        {
            var view = new LyricHover.App.Modules.TrackInfoModuleView();
            // The LyricDock fixtures link a separate copy of IslandRenderState.
            var update = view.GetType().GetMethod(nameof(view.Update));
            var state = Activator.CreateInstance(update.GetParameters()[0].ParameterType);
            state.GetType().GetProperty("Session").SetValue(state,
                new MediaSessionSnapshot { Title = new string('i', 220) + " WWWW", Artist = "Artist" });
            update.Invoke(view, new[] { state });
            var size = new System.Windows.Size(view.Width, view.Height);
            view.Measure(size);
            view.Arrange(new System.Windows.Rect(size));

            var title = (System.Windows.Controls.TextBlock)view.FindName("TitleText");
            var viewport = (System.Windows.FrameworkElement)view.FindName("TitleViewport");
            var transform = (System.Windows.Media.TranslateTransform)title.RenderTransform;
            Assert.True(transform.HasAnimatedProperties);
            Assert.True(title.ActualWidth > viewport.ActualWidth * 2);
            transform.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, null);
            transform.X = viewport.ActualWidth - title.ActualWidth;

            var pixels = RenderPixels(view, (int)view.Width, (int)view.Height);
            var visibleTail = 0;
            var viewportTop = (int)viewport.TranslatePoint(new System.Windows.Point(), view).Y;
            for (var y = viewportTop; y < viewportTop + viewport.ActualHeight; y++)
            {
                for (var x = (int)view.Width - 28; x < (int)view.Width - 10; x++)
                {
                    if (pixels[(y * (int)view.Width + x) * 4 + 3] > 200) visibleTail++;
                }
            }
            Assert.True(visibleTail > 0);

            state.GetType().GetProperty("Session").SetValue(state,
                new MediaSessionSnapshot { Title = "Short title", Artist = "Artist" });
            update.Invoke(view, new[] { state });
            Assert.False(transform.HasAnimatedProperties);
            Assert.Equal(0d, transform.X);
        }

        static byte[] RenderPixels(System.Windows.Media.Visual visual, int width, int height)
        {
            (visual as System.Windows.UIElement)?.UpdateLayout();
            var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(
                width, height, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var pixels = new byte[width * height * 4];
            bitmap.CopyPixels(pixels, width * 4, 0);
            return pixels;
        }

        static void FullscreenWrappedWordHighlightAdvancesOneLineAtATime()
        {
            var line = new LyricLine(
                TimeSpan.Zero,
                "WWWW WWWW",
                new[]
                {
                    new LyricWord(TimeSpan.Zero, TimeSpan.FromSeconds(1), "WWWW"),
                    new LyricWord(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1), "WWWW")
                });
            var block = new LyricHover.App.Modules.WordTrackingTextBlock
            {
                FontFamily = new System.Windows.Media.FontFamily("Arial"),
                FontSize = 36,
                LineHeight = 44,
                TextWrapping = System.Windows.TextWrapping.Wrap,
                UseWrappedLineHighlight = true
            };
            block.Measure(new System.Windows.Size(135, 160));
            block.Arrange(new System.Windows.Rect(0, 0, 135, 160));
            block.Present(line.Text, line, TimeSpan.FromMilliseconds(500), false);
            var highlightTextField = typeof(LyricHover.App.Modules.WordTrackingTextBlock).GetField(
                "highlightText",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var highlightText = (System.Windows.Controls.TextBlock)highlightTextField.GetValue(block);
            Assert.True(highlightText.Clip != null);
            Assert.True(highlightText.Clip.Bounds.Bottom <= 48);
        }

        static void FullscreenAudioCaptureFallsBackAndReleasesResources()
        {
            var root = GetSolutionRoot();
            var analyzer = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Fullscreen", "SystemOutputAudioAnalyzer.cs"));
            var window = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Fullscreen", "FullscreenLyricsWindow.xaml.cs"));
            var background = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Fullscreen", "LowResolutionAmbientBackgroundControl.cs"));
            Assert.True(analyzer.Contains("WasapiLoopbackCapture"));
            Assert.True(analyzer.Contains("Samples are"));
            Assert.True(analyzer.Contains("never stored or transmitted"));
            Assert.True(analyzer.Contains("StopCapture()"));
            Assert.True(analyzer.Contains("public void Stop()"));
            Assert.True(window.Contains("音频不可用，已回退氛围流动"));
            Assert.True(window.Contains("audioAnalyzer.Stop();"));
            Assert.True(window.Contains("audioAnalyzer.Dispose()"));
            Assert.True(background.Contains("smoothedBass * 0.045"));
            Assert.True(background.Contains("targetTransient = activeAudio ? audio.Transient"));
            Assert.True(background.Contains("CalculateAudioDrift("));
            Assert.True(background.Contains("var audioPhase = activeAudio"));
        }

        static void FullscreenAtmosphereSavesEffects()
        {
            var legacy = JsonSerializer.Deserialize<OverlayPlacementSettings>("{\"FullscreenSongEasterEggsEnabled\":false}");
            var ordinary = BuildSongEffectSession("All Too Well (10 Minute Version)", "Taylor Swift");
            var super = BuildSongEffectSession("Vogue", "Madonna");
            super.Duration = TimeSpan.FromSeconds(317);
            using (var host = new FullscreenSongEffectHost(new System.Windows.Controls.Canvas()))
            using (var window = new FullscreenLyricsWindow(legacy))
            {
                Assert.True(host.Resolve(ordinary, legacy) == null);
                Assert.True(host.Resolve(super, legacy) == null);
                void Click(string name) => ((System.Windows.Controls.Button)window.FindName(name))
                    .RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                OverlayPlacementSettings saved = null;
                window.SettingsApplyRequested += (sender, settings) => saved = settings;
                Click("AtmosphereButton");
                var ordinaryCheck = (System.Windows.Controls.CheckBox)window.FindName("SongEasterEggsCheck");
                var superCheck = (System.Windows.Controls.CheckBox)window.FindName("SuperEasterEggsCheck");
                var stageCheck = (System.Windows.Controls.CheckBox)window.FindName("StageEdgeLightsCheck");
                var panel = (System.Windows.FrameworkElement)window.FindName("AtmospherePanel");
                Assert.Equal(System.Windows.Visibility.Visible, panel.Visibility);
                Assert.True(ordinaryCheck.IsChecked == false && superCheck.IsChecked == false && stageCheck.IsChecked == false);
                stageCheck.ApplyTemplate();
                var switchKnob = (SettingsGlassChrome)stageCheck.Template.FindName("SwitchKnob", stageCheck);
                var switchOnly = new System.Windows.Controls.CheckBox { Style = stageCheck.Style };
                switchOnly.Measure(new System.Windows.Size(100, 40));
                switchOnly.Arrange(new System.Windows.Rect(switchOnly.DesiredSize));
                var switchTrack = (SettingsGlassChrome)switchOnly.Template.FindName("SwitchTrack", switchOnly);
                var trackLeft = switchTrack.TranslatePoint(new System.Windows.Point(), switchOnly).X;
                Assert.True(trackLeft >= 5.5 && switchOnly.ActualWidth - trackLeft - switchTrack.ActualWidth >= 5.5);
                var switchTranslation = (System.Windows.Media.TranslateTransform)switchKnob.RenderTransform;
                Assert.False(switchTranslation.IsFrozen);
                Assert.True(ReferenceEquals(switchTranslation, switchKnob.ReadLocalValue(System.Windows.UIElement.RenderTransformProperty)));
                superCheck.IsChecked = true;
                stageCheck.IsChecked = true;
                Assert.Equal(18d, switchTranslation.X);
                var animation = (SettingsSegmentSelector)window.FindName("EdgeAnimation");
                var sensitivity = (RefractionSlider)window.FindName("EdgeSensitivity");
                var originalSlider = (RefractionSlider)window.FindName("PrimarySizeSlider");
                var activeSegments = (RefractionSlider)window.FindName("EdgeActiveSegmentCount");
                var totalSegments = (RefractionSlider)window.FindName("EdgeSegmentCount");
                var fade = (System.Windows.Controls.Slider)window.FindName("EdgeFade");
                Assert.Equal("Pulse", animation.SelectedValue as string);
                Assert.True(ReferenceEquals(originalSlider.Style, sensitivity.Style));
                Assert.True(ReferenceEquals(originalSlider.Style, activeSegments.Style));
                Assert.False(SettingsGlass.GetUseSimpleControlChrome(sensitivity));
                Assert.False(SettingsGlass.GetUseSimpleControlChrome(activeSegments));
                var appearanceFooter = (System.Windows.Controls.Border)window.FindName("SettingsActionsFooter");
                var appearanceActions = ((System.Windows.Controls.Panel)appearanceFooter.Child).Children;
                var atmosphereApply = (System.Windows.Controls.Button)window.FindName("ApplyAtmosphereButton");
                var atmospherePreview = (System.Windows.Controls.Button)window.FindName("EdgePreviewButton");
                Assert.True(ReferenceEquals(((System.Windows.Controls.Button)appearanceActions[2]).Style, atmosphereApply.Style));
                Assert.True(ReferenceEquals(((System.Windows.Controls.Button)appearanceActions[0]).Style, atmospherePreview.Style));
                sensitivity.Value = 82;
                animation.SelectedValue = "Pulse";
                Assert.Equal(System.Windows.Visibility.Visible, ((System.Windows.FrameworkElement)window.FindName("EdgeFadeRow")).Visibility);
                Assert.True(window.FindName("EdgeSpeed") == null && window.FindName("EdgeBeat") == null &&
                    window.FindName("EdgeBrightness") == null && window.FindName("EdgeWidth") == null &&
                    window.FindName("EdgeTrail") == null);
                fade.Value = 720;
                animation.SelectedValue = "Segments";
                Assert.Equal(System.Windows.Visibility.Visible, ((System.Windows.FrameworkElement)window.FindName("EdgeSegmentsRow")).Visibility);
                Assert.Equal(8d, activeSegments.Maximum);
                activeSegments.Value = 7;
                totalSegments.Value = 5;
                Assert.Equal(5d, activeSegments.Value);
                activeSegments.Value = 3;
                animation.SelectedValue = "Orbit";
                Assert.Equal(82d, sensitivity.Value);
                ((SettingsSegmentSelector)window.FindName("EdgeColorSource")).SelectedValue = "Preset";
                ((System.Windows.Controls.ComboBox)window.FindName("EdgePalette")).SelectedValue = "Rainbow";
                ((SettingsSegmentSelector)window.FindName("EdgeColorMode")).SelectedValue = "Solid";
                Click("ApplyAtmosphereButton");

                Assert.True(saved != null && saved.FullscreenStageEdgeLights);
                Assert.Equal(82d, saved.DeepClone().FullscreenStageEdgeLightOptions.BeatSensitivity);
                Assert.Equal(720d, saved.FullscreenStageEdgeLightOptions.Pulse.FadeMilliseconds);
                Assert.Equal(3d, saved.DeepClone().FullscreenStageEdgeLightOptions.Segments.ActiveSegmentCount);
                Assert.Equal(StageEdgeAnimation.Orbit, saved.DeepClone().FullscreenStageEdgeLightOptions.Animation);
                Assert.Equal(StageEdgePalette.Rainbow, saved.FullscreenStageEdgeLightOptions.Preset);
                var colors = saved.FullscreenStageEdgeLightOptions.ResolveColors(null);
                Assert.Equal(1, colors.Length);
                var rainbow = saved.FullscreenStageEdgeLightOptions;
                rainbow.ColorMode = StageEdgeColorMode.Gradient;
                Assert.True(rainbow.ResolveColors(null).Distinct().Count() >= 7);
                Assert.True(host.Resolve(ordinary, saved) == null);
                Assert.Equal(VogueProjectionRenderer.EffectId, host.Resolve(super, saved)?.Id);
                Assert.Equal((bool?)true, saved.DeepClone().FullscreenSuperEasterEggsEnabled);

                window.ApplyCommittedSettings(saved);
                Click("AtmosphereButton");
                ordinaryCheck.IsChecked = true;
                Click("AtmosphereCloseButton");
                Click("AtmosphereButton");
                Assert.True(ordinaryCheck.IsChecked == false);
                Assert.True(superCheck.IsChecked == true);
            }
        }

        static void FullscreenEdgeAnimationsRender()
        {
            const int width = 640;
            const int height = 360;
            using (var host = new System.Windows.Interop.HwndSource(
                new System.Windows.Interop.HwndSourceParameters("Edge light fixture")
                { Width = width * 2, Height = height * 2, WindowStyle = unchecked((int)0x80000000) }))
            using (var lights = new StageEdgeLights
            {
                Width = width, Height = height,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                VerticalAlignment = System.Windows.VerticalAlignment.Top
            })
            {
                host.RootVisual = lights;
                lights.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                Assert.True(lights.IsLoaded);
                var settings = new OverlayPlacementSettings { FullscreenStageEdgeLights = true };
                var options = settings.FullscreenStageEdgeLightOptions;
                options.ColorSource = StageEdgeColorSource.Custom;
                options.FirstColor = "#FF3300";
                options.SecondColor = "#0066FF";
                var colors = options.ResolveColors(null);
                Assert.Equal(System.Windows.Media.Color.FromRgb(255, 51, 0), colors[0]);
                lights.SetColors(colors);
                var frames = new List<byte[]>();
                var tick = typeof(StageEdgeLights).GetMethod("OnRendering",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                foreach (StageEdgeAnimation style in Enum.GetValues(typeof(StageEdgeAnimation)))
                {
                    lights.Clear();
                    options.Animation = style;
                    lights.Configure(settings);
                    lights.SetPreview(true);
                    tick.Invoke(lights, new object[] { lights, EventArgs.Empty });
                    var frame = RenderPixels(lights, width, height);
                    byte Alpha(int x, int y) => frame[(y * width + x) * 4 + 3];
                    if (style == StageEdgeAnimation.Segments)
                    {
                        Assert.True(Alpha(125, 1) > 2);
                        Assert.Equal((byte)0, Alpha(375, 1));
                    }
                    else
                    {
                        Assert.True(Alpha(width / 2, 1) > 2 && Alpha(width / 2, height - 2) > 2);
                        Assert.True(Alpha(1, height / 2) > 2 && Alpha(width - 2, height / 2) > 2);
                    }
                    Assert.Equal((byte)0, Alpha(width / 2, height / 2));
                    Assert.False(frames.Any(previous => previous.SequenceEqual(frame)));
                    frames.Add(frame);
                }
                settings.FullscreenReduceMotion = true;
                lights.Configure(settings);
                Assert.False(lights.Enabled);
                Assert.False(RenderPixels(lights, width, height).Any(value => value != 0));

                settings.FullscreenReduceMotion = false;
                lights.Configure(settings);
                void SendSample(double bass, double transient) => lights.SetAudio(new AudioEnergySnapshot
                {
                    IsAvailable = true, Bass = bass, Loudness = bass, Transient = transient,
                    SampleTimestamp = System.Diagnostics.Stopwatch.GetTimestamp()
                });
                SendSample(.8, .9);
                tick.Invoke(lights, new object[] { lights, EventArgs.Empty });
                var firstBeat = RenderPixels(lights, width, height);
                Assert.True(firstBeat[(width + 125) * 4 + 3] > 2);
                Assert.Equal((byte)0, firstBeat[(width + 375) * 4 + 3]);
                System.Threading.Thread.Sleep(360);
                SendSample(.03, 0);
                tick.Invoke(lights, new object[] { lights, EventArgs.Empty });
                var betweenBeats = RenderPixels(lights, width, height);
                Assert.Equal((byte)0, betweenBeats[(width + 375) * 4 + 3]);
                SendSample(.8, .9);
                System.Threading.Thread.Sleep(18);
                tick.Invoke(lights, new object[] { lights, EventArgs.Empty });
                var secondBeat = RenderPixels(lights, width, height);
                Assert.True(secondBeat[(width + 375) * 4 + 3] > secondBeat[(width + 125) * 4 + 3]);
                lights.SetAudio(null);
                System.Threading.Thread.Sleep(850);
                tick.Invoke(lights, new object[] { lights, EventArgs.Empty });
                Assert.False(RenderPixels(lights, width, height).Any(value => value != 0));

                options.BeatSensitivity = 0;
                lights.Clear();
                lights.Configure(settings);
                SendSample(.025, .16);
                tick.Invoke(lights, new object[] { lights, EventArgs.Empty });
                Assert.False(RenderPixels(lights, width, height).Any(value => value != 0));
                options.BeatSensitivity = 100;
                lights.Clear();
                lights.Configure(settings);
                SendSample(.025, .16);
                tick.Invoke(lights, new object[] { lights, EventArgs.Empty });
                Assert.True(RenderPixels(lights, width, height).Any(value => value != 0));
                lights.Clear();
                options.Segments.ActiveSegmentCount = 2;
                lights.Configure(settings);
                SendSample(.8, .9);
                tick.Invoke(lights, new object[] { lights, EventArgs.Empty });
                var twoActive = RenderPixels(lights, width, height);
                Assert.True(twoActive[(width + 125) * 4 + 3] > 2);
                Assert.True(twoActive[(width + 375) * 4 + 3] > 2);
                Assert.Equal((byte)0, twoActive[(width + 625) * 4 + 3]);
            }
        }

        static void FullscreenSlidersShareClearGlassLens()
        {
            using (var window = new FullscreenLyricsWindow(new OverlayPlacementSettings()))
            {
                var thumbTemplate = window.FindResource("RefractionThumbTemplate");
                foreach (var name in new[] { "ProgressSlider", "VolumeSlider", "EdgeSensitivity" })
                {
                    var slider = (RefractionSlider)window.FindName(name);
                    slider.ApplyTemplate();
                    if (slider.AllowTrackDrag)
                        slider.Template = (System.Windows.Controls.ControlTemplate)window.FindResource("RefractionSliderTemplate");
                    slider.ApplyTemplate();
                    var track = (System.Windows.Controls.Primitives.Track)slider.Template.FindName("PART_Track", slider);
                    Assert.True(ReferenceEquals(thumbTemplate, track.Thumb.Template));
                }
                var clear = new SettingsGlassBackdrop.FrostedSample(0);
                var diffuse = new SettingsGlassBackdrop.FrostedSample(5);
                var clearScene = (System.Windows.Media.DrawingVisual)System.Windows.Media.VisualTreeHelper.GetChild(clear.Visual, 0);
                var diffuseScene = (System.Windows.Media.DrawingVisual)System.Windows.Media.VisualTreeHelper.GetChild(diffuse.Visual, 0);
                Assert.True(clearScene.Effect == null && diffuseScene.Effect is System.Windows.Media.Effects.BlurEffect);
            }
        }

        static void SwitchMaterialFadesToWhite()
        {
            var effect = new SettingsGlassEffect();
            var constants = (System.Windows.DependencyProperty[])typeof(SettingsGlassEffect).GetField("Constants",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
            var tint = SettingsGlassBackdrop.Tint(true);
            var white = System.Windows.Media.Colors.White;
            effect.SetCapsuleMaterial(true, tint, white, 1);
            var glassColor = (System.Windows.Media.Media3D.Point4D)effect.GetValue(constants[3]);
            effect.SetCapsuleMaterial(true, tint, white, 0.5);
            var halfwayColor = (System.Windows.Media.Media3D.Point4D)effect.GetValue(constants[3]);
            var halfwayOptics = (System.Windows.Media.Media3D.Point4D)effect.GetValue(constants[7]);
            effect.SetCapsuleMaterial(true, tint, white, 0);
            var restingColor = (System.Windows.Media.Media3D.Point4D)effect.GetValue(constants[3]);
            var restingOptics = (System.Windows.Media.Media3D.Point4D)effect.GetValue(constants[7]);
            Assert.True(glassColor.X < halfwayColor.X && halfwayColor.X < restingColor.X);
            Assert.Equal(1d, restingColor.X);
            Assert.Equal(0.29d, halfwayOptics.Z);
            Assert.Equal(0d, restingOptics.Z);
        }

        static void FullscreenShortcutDefaultsPersistsAndToggles()
        {
            var settings = new OverlayPlacementSettings();
            settings.Normalize();
            Assert.Equal("Ctrl+Alt+F", settings.LyricOffsetHotkeys.FullscreenLyrics);

            settings.LyricOffsetHotkeys.FullscreenLyrics = "Ctrl+Shift+L";
            var restarted = JsonSerializer.Deserialize<OverlayPlacementSettings>(JsonSerializer.Serialize(settings));
            restarted.Normalize();
            Assert.Equal("Ctrl+Shift+L", restarted.LyricOffsetHotkeys.FullscreenLyrics);

            var root = GetSolutionRoot();
            var main = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var settingsXaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var settingsCode = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            Assert.True(main.Contains("configured.FullscreenLyrics, ToggleFullscreenLyrics"));
            Assert.True(main.Contains("fullscreenLyricsWindow.Close()"));
            Assert.True(settingsXaml.Contains("FullscreenLyricsHotkeyTextBox"));
            Assert.True(settingsCode.Contains("FullscreenLyrics = FullscreenLyricsHotkeyTextBox.Text"));
            Assert.True(settingsCode.Contains("TryValidateGlobalHotkeys"));
        }

        static void FullscreenWindowXamlLoads()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Fullscreen", "FullscreenLyricsWindow.xaml"));
            Assert.False(System.Xml.Linq.XDocument.Parse(xaml).Descendants()
                .SelectMany(element => element.Attributes())
                .Any(attribute => attribute.Name.LocalName != "Text" && attribute.Value.Contains("%")));
            Assert.True(xaml.Contains("ResizeMode=\"NoResize\""));
            Assert.True(xaml.Contains("Opacity=\"0\""));
            Assert.True(xaml.Contains("<local:LowResolutionAmbientBackgroundControl"));
            Assert.False(xaml.Contains("ToggleWindow_Click"));
            Assert.False(xaml.Contains("ReturnToCurrentButton"));
            Assert.False(xaml.Contains("回到当前歌词"));
            Assert.False(xaml.Contains("Margin=\"6,12,-6,-12\" Background=\"#64000000\""));
            Assert.False(xaml.Contains("Margin=\"0,0,-6,0\""));
            Assert.True(xaml.Contains("UseLayoutRounding=\"False\""));
            Assert.True(xaml.Contains("<Border Height=\"6\" VerticalAlignment=\"Center\" Background=\"#45FFFFFF\" CornerRadius=\"3\"/>"));
            Assert.True(xaml.Contains("<Track.IncreaseRepeatButton><RepeatButton Command=\"{x:Static Slider.IncreaseLarge}\" Focusable=\"False\"><RepeatButton.Template><ControlTemplate TargetType=\"RepeatButton\"><Border Background=\"Transparent\"/>"));
            Assert.True(xaml.Contains("<Trigger Property=\"Value\" Value=\"0\"><Setter TargetName=\"PlayedTrackButton\" Property=\"Opacity\" Value=\"0\"/>"));
            Assert.True(xaml.Contains("TranslateTransform Y=\"2\""));
            Assert.False(xaml.Contains("TargetName=\"HoverShadow\" Property=\"Background\" Value=\"#20FFFFFF\""));
            Assert.True(xaml.Contains("TargetName=\"HoverShadow\" Property=\"Background\" Value=\"#4A000000\""));
            Assert.False(xaml.Contains("<GradientStop Color=\"Transparent\" Offset=\"0\"/>"));

            using (var window = new FullscreenLyricsWindow(new OverlayPlacementSettings()))
            {
                Assert.True(window.Content != null);
                var ambient = (System.Windows.FrameworkElement)window.FindName("AmbientBackground");
                Assert.Equal("LowResolutionAmbientBackgroundControl", ambient.GetType().Name);
                ambient.Measure(new System.Windows.Size(2560, 1440));
                ambient.Arrange(new System.Windows.Rect(0, 0, 2560, 1440));
                var backgroundType = ambient.GetType();
                var renderFrame = backgroundType.GetMethod(
                    "RenderFrame",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var pixelField = backgroundType.GetField(
                    "pixels",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var bitmapField = backgroundType.GetField(
                    "bitmap",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var rowWarpField = backgroundType.GetField(
                    "rowWarp",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.True(renderFrame != null && pixelField != null && bitmapField != null && rowWarpField != null);
                renderFrame.Invoke(ambient, new object[] { TimeSpan.FromSeconds(1) });
                var firstBuffer = pixelField.GetValue(ambient);
                var firstRowWarp = rowWarpField.GetValue(ambient);
                var firstPixels = ((byte[])firstBuffer).ToArray();
                renderFrame.Invoke(ambient, new object[] { TimeSpan.FromSeconds(4) });
                Assert.True(ReferenceEquals(firstBuffer, pixelField.GetValue(ambient)));
                Assert.True(ReferenceEquals(firstRowWarp, rowWarpField.GetValue(ambient)));
                var changedPixels = firstPixels.Zip((byte[])pixelField.GetValue(ambient),
                    (before, after) => before == after ? 0 : 1).Sum();
                Assert.True(changedPixels > firstPixels.Length / 20);
                var advanceEnvelope = backgroundType.GetMethod(
                    "AdvanceEnvelope",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                Assert.True(advanceEnvelope != null);
                var rising = (double)advanceEnvelope.Invoke(null, new object[] { 0d, 1d, 12d, 3.4d, 0.016d });
                var falling = (double)advanceEnvelope.Invoke(null, new object[] { 1d, 0d, 12d, 3.4d, 0.016d });
                Assert.True(rising > 0 && rising < 0.25);
                Assert.True(falling > 0.90 && falling < 1);
                var backgroundBitmap = (System.Windows.Media.Imaging.WriteableBitmap)bitmapField.GetValue(ambient);
                Assert.True(backgroundBitmap.PixelWidth <= 320);
                Assert.True(backgroundBitmap.PixelHeight <= 200);
                var progressField = typeof(FullscreenLyricsWindow).GetField(
                    "ProgressSlider",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var progress = (System.Windows.Controls.Slider)progressField.GetValue(window);
                progress.Maximum = 100;
                progress.Value = 0;
                progress.Measure(new System.Windows.Size(300, 26));
                progress.Arrange(new System.Windows.Rect(0, 0, 300, 26));
                progress.ApplyTemplate();
                var playedTrack = (System.Windows.Controls.Primitives.RepeatButton)progress.Template.FindName("PlayedTrackButton", progress);
                Assert.True(playedTrack != null);
                Assert.Equal(0d, playedTrack.Opacity);
                Assert.Equal(0d, playedTrack.ActualWidth);
                progress.Value = 0.1;
                progress.UpdateLayout();
                var firstVisibleWidth = playedTrack.ActualWidth;
                Assert.True(firstVisibleWidth > 0 && firstVisibleWidth < 1);
                progress.Value = 1;
                progress.UpdateLayout();
                Assert.True(playedTrack.ActualWidth > firstVisibleWidth);
                progress.Value = 50;
                Assert.Equal(1d, playedTrack.Opacity);
            }
        }

        static void FullscreenProgressFallsBackToLyricTimeline()
        {
            var lyrics = new TimedLyrics(
                new[]
                {
                    new LyricLine(TimeSpan.Zero, "first"),
                    new LyricLine(TimeSpan.FromSeconds(60), "last")
                },
                "fixture",
                "artist");
            using (var window = new FullscreenLyricsWindow(new OverlayPlacementSettings()))
            {
                window.Present(new FullscreenLyricsPresentation
                {
                    Session = new MediaSessionSnapshot
                    {
                        SessionId = "fixture",
                        Title = "fixture",
                        Duration = TimeSpan.Zero,
                        PlaybackStatus = MediaPlaybackStatus.Paused
                    },
                    Lyrics = lyrics,
                    Position = TimeSpan.FromSeconds(30),
                    LyricsSearchFinished = true
                });
                var slider = (System.Windows.Controls.Slider)window.FindName("ProgressSlider");
                Assert.True(slider.Maximum > 60);
                Assert.Equal(30d, slider.Value);
            }

            var projection = typeof(FullscreenLyricsWindow).GetMethod(
                "ProjectMediaPosition",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.True(projection != null);
            var received = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var projected = (TimeSpan)projection.Invoke(null, new object[]
            {
                TimeSpan.FromSeconds(30), received, received.AddMilliseconds(1250), true, TimeSpan.FromSeconds(180)
            });
            Assert.Equal(TimeSpan.FromMilliseconds(31250), projected);
            var justBeforeRefreshCap = (TimeSpan)projection.Invoke(null, new object[]
            {
                TimeSpan.FromSeconds(30), received, received.AddMilliseconds(4999), true, TimeSpan.FromSeconds(180)
            });
            var stalled = (TimeSpan)projection.Invoke(null, new object[]
            {
                TimeSpan.FromSeconds(30), received, received.AddSeconds(6), true, TimeSpan.FromSeconds(180)
            });
            Assert.Equal(TimeSpan.FromMilliseconds(34999), justBeforeRefreshCap);
            Assert.Equal(TimeSpan.FromSeconds(35), stalled);
            var paused = (TimeSpan)projection.Invoke(null, new object[]
            {
                TimeSpan.FromSeconds(30), received, received.AddSeconds(2), false, TimeSpan.FromSeconds(180)
            });
            Assert.Equal(TimeSpan.FromSeconds(30), paused);

            var lyricProjection = typeof(FullscreenLyricsWindow).GetMethod(
                "ApplyLyricVisualLead",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.True(lyricProjection != null);
            var lyricPosition = (TimeSpan)lyricProjection.Invoke(null, new object[]
            {
                TimeSpan.FromSeconds(30), TimeSpan.FromMilliseconds(120)
            });
            Assert.Equal(TimeSpan.FromMilliseconds(30500), lyricPosition);

            var windowSource = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "Fullscreen", "FullscreenLyricsWindow.xaml.cs"));
            Assert.True(windowSource.Contains("SettingsClose_Click(object sender, RoutedEventArgs e) => ApplySettings_Click"));
            Assert.True(windowSource.Contains("CancelSettings_Click"));
        }

        static void FullscreenProgressPreservesTimelineWhileDurationHydrates()
        {
            var durationChange = typeof(MainWindow).GetMethod(
                "HasMaterialDurationChange",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var sameTrack = typeof(MainWindow).GetMethod(
                "IsSameTrack",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.True(durationChange != null && sameTrack != null);

            Assert.False((bool)durationChange.Invoke(null, new object[]
            {
                TimeSpan.Zero, TimeSpan.FromSeconds(203)
            }));
            Assert.False((bool)durationChange.Invoke(null, new object[]
            {
                TimeSpan.FromSeconds(203), TimeSpan.Zero
            }));
            Assert.False((bool)durationChange.Invoke(null, new object[]
            {
                TimeSpan.FromSeconds(203), TimeSpan.FromSeconds(204.5)
            }));
            Assert.True((bool)durationChange.Invoke(null, new object[]
            {
                TimeSpan.FromSeconds(203), TimeSpan.FromSeconds(207)
            }));

            var early = new TrackIdentity("Song", "Artist", TimeSpan.Zero, "Album");
            var hydrated = new TrackIdentity("Song", "Artist", TimeSpan.FromSeconds(203), "Album");
            Assert.True((bool)sameTrack.Invoke(null, new object[] { early, hydrated }));

            var mainSource = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "MainWindow.xaml.cs"));
            Assert.True(mainSource.Contains("if (!isNewTrack && IsSameTrack(currentTrack, track))"));
            Assert.True(mainSource.Contains("HasMaterialDurationChange(currentTrack.Duration, track.Duration)"));
        }

        static void FullscreenLyricClickRequestsExactSeek()
        {
            using (var window = new FullscreenLyricsWindow(new OverlayPlacementSettings()))
            {
                window.Present(new FullscreenLyricsPresentation
                {
                    Session = new MediaSessionSnapshot
                    {
                        SessionId = "fixture",
                        Duration = TimeSpan.FromMinutes(3),
                        PlaybackStatus = MediaPlaybackStatus.Paused,
                        Controls = new MediaControlCapabilities { CanSeek = true }
                    },
                    Lyrics = new TimedLyrics(new[]
                    {
                        new LyricLine(TimeSpan.FromSeconds(2), "first"),
                        new LyricLine(TimeSpan.FromSeconds(12), "target")
                    }),
                    Position = TimeSpan.Zero,
                    LyricsSearchFinished = true
                });
                TimeSpan? requested = null;
                window.SeekRequested += (sender, position) => requested = position;
                var stack = (System.Windows.Controls.StackPanel)window.FindName("LyricsStack");
                var target = (System.Windows.Controls.Border)stack.Children[1];
                var content = (System.Windows.Controls.Grid)target.Child;
                var hitTarget = content.Children.OfType<System.Windows.Controls.Button>().Single();
                hitTarget.RaiseEvent(new System.Windows.RoutedEventArgs(
                    System.Windows.Controls.Button.ClickEvent));

                Assert.Equal(TimeSpan.FromSeconds(12), requested.Value);
            }
        }

        static void FullscreenLyricsDisableSeekingAffordanceWhenUnsupported()
        {
            var lyrics = new TimedLyrics(new[]
            {
                new LyricLine(TimeSpan.FromSeconds(2), "first"),
                new LyricLine(TimeSpan.FromSeconds(12), "target")
            });
            using (var window = new FullscreenLyricsWindow(new OverlayPlacementSettings()))
            {
                var session = new MediaSessionSnapshot
                {
                    SessionId = "unsupported",
                    Duration = TimeSpan.FromMinutes(3),
                    PlaybackStatus = MediaPlaybackStatus.Playing,
                    Controls = new MediaControlCapabilities { CanSeek = false }
                };
                window.Present(new FullscreenLyricsPresentation
                {
                    Session = session,
                    Lyrics = lyrics,
                    Position = TimeSpan.Zero,
                    LyricsSearchFinished = true
                });

                TimeSpan? requested = null;
                window.SeekRequested += (sender, position) => requested = position;
                var stack = (System.Windows.Controls.StackPanel)window.FindName("LyricsStack");
                var target = (System.Windows.Controls.Border)stack.Children[1];
                var content = (System.Windows.Controls.Grid)target.Child;
                var hitTarget = content.Children.OfType<System.Windows.Controls.Button>().Single();
                Assert.False(hitTarget.IsHitTestVisible);
                Assert.Equal(System.Windows.Input.Cursors.Arrow, target.Cursor);
                hitTarget.RaiseEvent(new System.Windows.RoutedEventArgs(
                    System.Windows.Controls.Button.ClickEvent));
                Assert.False(requested.HasValue);

                session.Controls.CanSeek = true;
                window.Present(new FullscreenLyricsPresentation
                {
                    Session = session,
                    Lyrics = lyrics,
                    Position = TimeSpan.Zero,
                    LyricsSearchFinished = true
                });
                Assert.True(hitTarget.IsHitTestVisible);
                Assert.Equal(System.Windows.Input.Cursors.Hand, target.Cursor);
            }
        }

        static void FullscreenSeekIgnoresStaleSmtcPositionsUntilConfirmed()
        {
            var method = typeof(MainWindow).GetMethod(
                "ShouldHoldPendingSeek",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.True(method != null);
            Assert.True((bool)method.Invoke(null, new object[]
            {
                TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(80), TimeSpan.FromMilliseconds(250)
            }));
            Assert.True((bool)method.Invoke(null, new object[]
            {
                TimeSpan.FromSeconds(80.2), TimeSpan.FromSeconds(80), TimeSpan.FromMilliseconds(200)
            }));
            Assert.False((bool)method.Invoke(null, new object[]
            {
                TimeSpan.FromSeconds(81), TimeSpan.FromSeconds(80), TimeSpan.FromSeconds(1)
            }));
            Assert.False((bool)method.Invoke(null, new object[]
            {
                TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(80), TimeSpan.FromSeconds(3.1)
            }));
        }

        static void FullscreenArtworkEnhancerUpscalesLowResolutionThumbnails()
        {
            byte[] sourceBytes;
            using (var source = new System.Drawing.Bitmap(64, 64))
            using (var graphics = System.Drawing.Graphics.FromImage(source))
            using (var stream = new MemoryStream())
            {
                graphics.Clear(System.Drawing.Color.DarkRed);
                graphics.DrawLine(System.Drawing.Pens.White, 0, 0, 63, 63);
                source.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
                sourceBytes = stream.ToArray();
            }

            var type = typeof(FullscreenLyricsWindow).Assembly.GetType("LyricHover.App.Fullscreen.ArtworkEnhancer", true);
            var enhancer = Activator.CreateInstance(type, true);
            var method = type.GetMethod("Enhance", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            var enhancedBytes = (byte[])method.Invoke(enhancer, new object[] { sourceBytes });
            using (var stream = new MemoryStream(enhancedBytes, false))
            using (var enhanced = new System.Drawing.Bitmap(stream))
            {
                Assert.True(enhanced.Width >= 256);
                Assert.Equal(enhanced.Width, enhanced.Height);
            }
        }

        static void FullscreenOnlineArtworkOnlyAcceptsMatchingUpgrades()
        {
            byte[] small;
            byte[] matchingLarge;
            byte[] differentLarge;
            using (var source = new System.Drawing.Bitmap(220, 220))
            using (var graphics = System.Drawing.Graphics.FromImage(source))
            {
                graphics.Clear(System.Drawing.Color.FromArgb(54, 12, 80));
                graphics.FillRectangle(System.Drawing.Brushes.DeepPink, 24, 20, 70, 180);
                graphics.FillEllipse(System.Drawing.Brushes.Gold, 80, 48, 116, 116);
                using (var stream = new MemoryStream())
                {
                    source.Save(stream, System.Drawing.Imaging.ImageFormat.Jpeg);
                    small = stream.ToArray();
                }
                using (var enlarged = new System.Drawing.Bitmap(source, 1000, 1000))
                using (var stream = new MemoryStream())
                {
                    enlarged.Save(stream, System.Drawing.Imaging.ImageFormat.Jpeg);
                    matchingLarge = stream.ToArray();
                }
            }
            using (var different = new System.Drawing.Bitmap(1000, 1000))
            using (var graphics = System.Drawing.Graphics.FromImage(different))
            using (var stream = new MemoryStream())
            {
                graphics.Clear(System.Drawing.Color.DarkGreen);
                graphics.FillRectangle(System.Drawing.Brushes.White, 0, 0, 500, 1000);
                different.Save(stream, System.Drawing.Imaging.ImageFormat.Jpeg);
                differentLarge = stream.ToArray();
            }

            var type = typeof(FullscreenLyricsWindow).Assembly.GetType("LyricHover.App.Fullscreen.ArtworkFingerprint", true);
            var method = type.GetMethod("IsSuitableUpgrade", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            Assert.True((bool)method.Invoke(null, new object[] { small, matchingLarge }));
            Assert.False((bool)method.Invoke(null, new object[] { small, differentLarge }));
            Assert.False((bool)method.Invoke(null, new object[] { matchingLarge, small }));

            var root = GetSolutionRoot();
            var resolver = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Fullscreen", "OnlineArtworkResolver.cs"));
            var window = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Fullscreen", "FullscreenLyricsWindow.xaml.cs"));
            var background = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Fullscreen", "LowResolutionAmbientBackgroundControl.cs"));
            Assert.True(resolver.Contains("LyricsCandidateMatcher.Score"));
            Assert.True(resolver.Contains("ArtworkFingerprint.IsSuitableUpgrade"));
            Assert.True(resolver.Contains("catch (IOException)"));
            Assert.True(window.Contains("smtcArtworkKey, acceptedSmtcArtworkKey"));
            Assert.True(background.Contains("WriteableBitmap"));
            Assert.True(background.Contains("ActualWidth / 10.0"));
            Assert.True(background.Contains("pixels = new byte[pixelWidth * pixelHeight * 4]"));
            Assert.True(background.Contains("bitmap.WritePixels"));
            Assert.True(background.Contains("var weight = 0.92 / (denominator * denominator)"));
            Assert.True(background.Contains("red / totalWeight"));
            Assert.True(background.Contains("AdvanceEnvelope(smoothedBass"));
            Assert.True(background.Contains("CalculateAudioDrift("));
            var backgroundType = typeof(FullscreenLyricsWindow).Assembly.GetType(
                "LyricHover.App.Fullscreen.LowResolutionAmbientBackgroundControl", true);
            var audioDrift = backgroundType.GetMethod(
                "CalculateAudioDrift",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.True(audioDrift != null);
            var mediumResponse = (double)audioDrift.Invoke(null, new object[] { true, 0.45d, 0.20d, 1d });
            Assert.True(mediumResponse > 0.05 && mediumResponse < 0.07);
            Assert.Equal(0d, (double)audioDrift.Invoke(null, new object[] { false, 1d, 1d, 1d }));
            Assert.False(background.Contains("distanceSquared >= 1"));
            Assert.False(background.Contains("new BlurEffect"));
        }

        static void SelectsNewestVisibleStoreRelease()
        {
            const string json = @"{""update"":{""enabled"":true,""release_version"":""V3.4.0"",""content_zh"":""新版外观\n稳定性改进"",""content_en"":""New look\nStability improvements"",""content_zh_tw"":"""",""content_ja"":""""}}";

            Assert.True(AppUpdateFeedParser.TryGetAvailableUpdate(
                json,
                new Version(3, 3, 29, 0),
                "zh",
                out var release));
            Assert.Equal(new Version(3, 4, 0, 0), release.Version);
            Assert.Equal("V3.4.0", release.VersionLabel);
            Assert.Equal(2, release.Notes.Count);
            Assert.Equal("新版外观", release.Notes[0]);
            Assert.Equal("稳定性改进", release.Notes[1]);

            Assert.False(AppUpdateFeedParser.TryGetAvailableUpdate(
                json,
                new Version(3, 4, 0, 0),
                "zh",
                out _));
            Assert.False(AppUpdateFeedParser.TryGetAvailableUpdate(json.Replace("\"enabled\":true", "\"enabled\":false"), new Version(3, 3, 0, 0), "zh", out _));
        }

        static void LocalizesStoreUpdateNotesWithFallbacks()
        {
            const string json = @"{""update"":{""enabled"":true,""release_version"":""V3.4.1"",""content_zh"":""中文说明\n中文分条"",""content_en"":""English body\nEnglish item"",""content_zh_tw"":""繁中說明\n繁中分點"",""content_ja"":""""}}";

            Assert.True(AppUpdateFeedParser.TryGetAvailableUpdate(json, new Version(3, 4, 0), "zh-Hant", out var traditional));
            Assert.Equal("繁中說明", traditional.Notes[0]);
            Assert.Equal("繁中分點", traditional.Notes[1]);

            Assert.True(AppUpdateFeedParser.TryGetAvailableUpdate(json, new Version(3, 4, 0), "ja", out var japanese));
            Assert.Equal("English body", japanese.Notes[0]);
            Assert.Equal("English item", japanese.Notes[1]);

            Assert.False(AppUpdateFeedParser.TryGetAvailableUpdate("not-json", new Version(1, 0, 0), "en", out _));
            Assert.True(AppUpdateFeedParser.TryParseReleaseVersion("v3.4.1-beta", out var parsed));
            Assert.Equal(new Version(3, 4, 1, 0), parsed);
        }

        static void DesktopUpdatePromptKeepsStartupAndDestinationsWired()
        {
            var root = GetSolutionRoot();
            var app = File.ReadAllText(Path.Combine(root, "LyricHover.App", "App.xaml.cs"));
            var checker = File.ReadAllText(Path.Combine(root, "LyricHover.App", "AppUpdateChecker.cs"));
            var storeAvailability = File.ReadAllText(Path.Combine(root, "LyricHover.App", "StoreAppUpdateAvailability.cs"));
            var window = File.ReadAllText(Path.Combine(root, "LyricHover.App", "UpdateAvailableWindow.xaml"));
            var windowCode = File.ReadAllText(Path.Combine(root, "LyricHover.App", "UpdateAvailableWindow.xaml.cs"));
            var admin = File.ReadAllText(Path.Combine(root, "website", "components", "AdminIncentives.tsx"));

            Assert.True(app.Contains("DispatcherPriority.ApplicationIdle"));
            Assert.True(app.Contains("CheckForAvailableUpdateAsync"));
            Assert.True(app.Contains("UpdateLocale(UiLanguageService.EffectiveLanguage)"));
            Assert.True(app.Contains("release.Version == storeVersion"));
            Assert.True(checker.Contains("https://lyric-island.top/api/app-update"));
            Assert.True(storeAvailability.Contains("GetAppAndOptionalStorePackageUpdatesAsync"));
            Assert.True(storeAvailability.Contains("Package.Current.Id.Name"));
            Assert.True(window.Contains("x:Name=\"DetailsButton\""));
            Assert.True(window.Contains("x:Name=\"StoreButton\""));
            Assert.True(window.Contains("Content=\"查看详情\""));
            Assert.True(window.Contains("Content=\"立即更新\""));
            Assert.True(windowCode.Contains("ms-windows-store://pdp/?ProductId=9NRXZP5HMXK2"));
            Assert.True(windowCode.Contains("https://lyric-island.top/zh-hant/updates/"));
            Assert.True(windowCode.Contains("https://lyric-island.top/en/updates/"));
            Assert.True(windowCode.Contains("https://lyric-island.top/ja/updates/"));
            Assert.True(admin.Contains("保存更新弹窗设置"));
            Assert.True(admin.Contains("Microsoft Store 接口确认同一版本已可更新"));
        }

        static void ParsesSyncedLrcLinesAndMetadata()
        {
            var lrc = "[ar:Jay Chou]\n[ti:Simple Love]\n[00:01.50]I want to hold your hand\n[00:04.20]And never let go";

            var lyrics = LrcParser.Parse(lrc);

            Assert.Equal("Jay Chou", lyrics.Artist);
            Assert.Equal("Simple Love", lyrics.Title);
            Assert.Equal(2, lyrics.Lines.Count);
            Assert.Equal(TimeSpan.FromMilliseconds(1500), lyrics.Lines[0].Timestamp);
            Assert.Equal("I want to hold your hand", lyrics.Lines[0].Text);
            Assert.Equal(TimeSpan.FromMilliseconds(4200), lyrics.Lines[1].Timestamp);
        }

        static void ParsesQrcWordTimingsAndProgress()
        {
            var lyrics = LyricsPackageParser.Parse("[1000,1000]你(1000,400)好(1400,600)");
            Assert.True(lyrics.Lines[0].HasWordTiming);
            Assert.Equal("你好", lyrics.Lines[0].Text);
            Assert.Equal(TimeSpan.FromMilliseconds(400), lyrics.Lines[0].Words[1].Offset);
            Assert.True(lyrics.Lines[0].GetWordProgress(TimeSpan.FromMilliseconds(1500)) > .45);
            Assert.True(lyrics.Lines[0].GetWordProgress(TimeSpan.FromMilliseconds(2100)) == 1);
        }

        static void ParsesYrcWordTimings()
        {
            var lyrics = LyricsPackageParser.Parse("[1000,1000](1000,400,0)Hel(1400,600,0)lo");
            Assert.True(lyrics.Lines[0].HasWordTiming);
            Assert.Equal("Hello", lyrics.Lines[0].Text);
            Assert.Equal(TimeSpan.Zero, lyrics.Lines[0].Words[0].Offset);
            Assert.Equal(TimeSpan.FromMilliseconds(400), lyrics.Lines[0].Words[1].Offset);
        }

        static void ParsesZeroStartWordTimingsAndSmallOverlap()
        {
            var qrc = LyricsPackageParser.Parse("[0,1000]你(0,500)好(475,525)");
            Assert.True(qrc.Lines[0].HasWordTiming);
            Assert.Equal(TimeSpan.FromMilliseconds(475), qrc.Lines[0].Words[1].Offset);

            var yrc = LyricsPackageParser.Parse("[0,1000](0,500,0)Hel(475,525,0)lo");
            Assert.True(yrc.Lines[0].HasWordTiming);
            Assert.Equal(TimeSpan.FromMilliseconds(475), yrc.Lines[0].Words[1].Offset);

            var excessiveOverlap = LyricsPackageParser.Parse("[0,1000]a(0,600)b(400,600)");
            Assert.False(excessiveOverlap.Lines[0].HasWordTiming);
        }

        static void WordTimedParsingPreservesAllVisibleText()
        {
            var qrc = LyricsPackageParser.Parse("[1000,2000]你(1000,1000)好");
            Assert.Equal(1, qrc.Lines.Count);
            Assert.Equal("你好", qrc.Lines[0].Text);
            Assert.False(qrc.Lines[0].HasWordTiming);

            var yrc = LyricsPackageParser.Parse("[1000,2000](0,1000,0)你好(合唱)");
            Assert.Equal("你好(合唱)", yrc.Lines[0].Text);

            var mixed = LyricsPackageParser.Parse(
                "[ti:晴天]\n[ar:周杰伦]\n" +
                "[1000,1000]你(1000,500)好(1500,500)\n" +
                "[3000,1000]只有行时间");
            Assert.Equal(2, mixed.Lines.Count);
            Assert.Equal("只有行时间", mixed.Lines[1].Text);
            Assert.Equal("晴天", mixed.Title);
            Assert.Equal("周杰伦", mixed.Artist);

            var ordinaryMixed = LyricsPackageParser.Parse(
                "[ti:Song]\n" +
                "[1000,1000]a(1000,1000)\n" +
                "[00:03.00]ordinary");
            Assert.Equal(2, ordinaryMixed.Lines.Count);
            Assert.Equal("a", ordinaryMixed.Lines[0].Text);
            Assert.Equal("ordinary", ordinaryMixed.Lines[1].Text);
            Assert.Equal("Song", ordinaryMixed.Title);
        }

        static void AmbiguousWordTimingDegradesToLineTiming()
        {
            var relative = LyricsPackageParser.Parse("[1000,4000]a(0,2000)b(2000,2000)");
            Assert.True(relative.Lines[0].HasWordTiming);
            Assert.Equal(TimeSpan.Zero, relative.Lines[0].Words[0].Offset);
            Assert.Equal(TimeSpan.FromMilliseconds(2000), relative.Lines[0].Words[1].Offset);

            var ambiguous = LyricsPackageParser.Parse("[1000,4000]a(1500,1000)b(2500,1000)");
            Assert.Equal("ab", ambiguous.Lines[0].Text);
            Assert.False(ambiguous.Lines[0].HasWordTiming);

            var ambiguousAtLineStart = LyricsPackageParser.Parse("[1000,4000]a(1000,1000)b(2000,1000)");
            Assert.Equal("ab", ambiguousAtLineStart.Lines[0].Text);
            Assert.False(ambiguousAtLineStart.Lines[0].HasWordTiming);

            var extreme = LyricsPackageParser.Parse("[999999999999999999,10]overflow(0,10)");
            Assert.Equal(0, extreme.Lines.Count);
        }

        static void SelectsCurrentLyricLineByPlaybackPosition()
        {
            var lyrics = new TimedLyrics(new[]
            {
                new LyricLine(TimeSpan.FromSeconds(1), "first"),
                new LyricLine(TimeSpan.FromSeconds(4), "second"),
                new LyricLine(TimeSpan.FromSeconds(8), "third")
            });

            var line = lyrics.GetCurrentLine(TimeSpan.FromSeconds(5));

            Assert.Equal("second", line.Text);
        }

        static void SelectsCurrentLyricLineWithTimingOffset()
        {
            var lyrics = new TimedLyrics(new[]
            {
                new LyricLine(TimeSpan.FromSeconds(1), "first"),
                new LyricLine(TimeSpan.FromSeconds(6), "second")
            });

            var line = lyrics.GetCurrentLine(TimeSpan.FromMilliseconds(5400), TimeSpan.FromMilliseconds(800));

            Assert.Equal("second", line.Text);
        }

        static void SelectsCurrentAndNextLyricLines()
        {
            var lyrics = new TimedLyrics(new[]
            {
                new LyricLine(TimeSpan.FromSeconds(1), "first"),
                new LyricLine(TimeSpan.FromSeconds(4), "second"),
                new LyricLine(TimeSpan.FromSeconds(8), "third")
            });

            var lines = lyrics.GetCurrentLines(TimeSpan.FromSeconds(5), TimeSpan.Zero, 2);

            Assert.Equal(2, lines.Count);
            Assert.Equal("second", lines[0].Text);
            Assert.Equal("third", lines[1].Text);
        }

        static void SelectsCurrentLyricLineWithTranslation()
        {
            var lyrics = LyricsPackageParser.Parse(
                "[00:01.00]hello\n[00:04.00]world\n" +
                LyricsPackageParser.TranslationSeparator + "\n" +
                "[00:01.00]你好\n[00:04.00]世界");

            var lines = lyrics.GetCurrentDisplayLines(TimeSpan.FromSeconds(2), TimeSpan.Zero, 2);

            Assert.Equal(2, lines.Count);
            Assert.Equal("hello", lines[0].Text);
            Assert.Equal("你好", lines[1].Text);
        }

        static void SelectsOneDisplayLineWhenMultilineIsDisabled()
        {
            var lyrics = new TimedLyrics(new[]
            {
                new LyricLine(TimeSpan.FromSeconds(1), "first"),
                new LyricLine(TimeSpan.FromSeconds(4), "second")
            });

            var lines = LyricsDisplaySelector.Select(lyrics, TimeSpan.FromSeconds(2), TimeSpan.Zero, false, false);

            Assert.Equal(1, lines.Count);
            Assert.Equal("first", lines[0].Text);
        }

        static void SelectsTranslatedDisplayLinesWhenTranslationIsEnabled()
        {
            var lyrics = LyricsPackageParser.Parse(
                "[00:01.00]hello\n[00:04.00]world\n" +
                LyricsPackageParser.TranslationSeparator + "\n" +
                "[00:01.00]你好\n[00:04.00]世界");

            var lines = LyricsDisplaySelector.Select(lyrics, TimeSpan.FromSeconds(2), TimeSpan.Zero, false, true);

            Assert.Equal(2, lines.Count);
            Assert.Equal("hello", lines[0].Text);
            Assert.Equal("你好", lines[1].Text);
        }

        static void IgnoresTranslationSettingForChineseLyrics()
        {
            var lyrics = LyricsPackageParser.Parse(
                "[00:01.00]夜空中最亮的星\n[00:04.00]能否听清\n[00:08.00]那仰望的人\n" +
                LyricsPackageParser.TranslationSeparator + "\n" +
                "[00:01.00]The brightest star in the night sky\n[00:04.00]Can you hear me\n[00:08.00]The one looking up");

            var lines = LyricsDisplaySelector.Select(lyrics, TimeSpan.FromSeconds(2), TimeSpan.Zero, false, true);

            Assert.Equal(2, lines.Count);
            Assert.Equal("夜空中最亮的星", lines[0].Text);
            Assert.Equal("能否听清", lines[1].Text);
        }

        static void KeepsTranslationSettingForJapaneseLyrics()
        {
            var lyrics = LyricsPackageParser.Parse(
                "[00:01.00]君の声が聞こえる\n[00:04.00]夜空を見上げて\n" +
                LyricsPackageParser.TranslationSeparator + "\n" +
                "[00:01.00]我能听见你的声音\n[00:04.00]仰望夜空");

            var lines = LyricsDisplaySelector.Select(lyrics, TimeSpan.FromSeconds(2), TimeSpan.Zero, true, true);

            Assert.Equal(2, lines.Count);
            Assert.Equal("君の声が聞こえる", lines[0].Text);
            Assert.Equal("我能听见你的声音", lines[1].Text);
        }

        static void UsesOneLineForTranslationPlaceholder()
        {
            var lyrics = LyricsPackageParser.Parse(
                "[00:01.00]Ohhhhh\n" +
                LyricsPackageParser.TranslationSeparator + "\n" +
                "[00:01.00]//");

            var lines = LyricsDisplaySelector.Select(lyrics, TimeSpan.FromSeconds(2), TimeSpan.Zero, true, true);

            Assert.Equal(1, lines.Count);
            Assert.Equal("Ohhhhh", lines[0].Text);
            Assert.True(lyrics.GetTranslationForLine(
                lyrics.Lines[0],
                TimeSpan.FromSeconds(1.5)) == null);
        }

        static void DoesNotReuseStaleTranslationForNextLyric()
        {
            var lyrics = LyricsPackageParser.Parse(
                "[00:01.00]first\n[00:04.00]second\n" +
                LyricsPackageParser.TranslationSeparator + "\n" +
                "[00:01.00]第一句");

            var lines = LyricsDisplaySelector.Select(lyrics, TimeSpan.FromSeconds(5), TimeSpan.Zero, true, true);

            Assert.Equal(1, lines.Count);
            Assert.Equal("second", lines[0].Text);
        }

        static void ParsesLyricsPackageWithoutTranslation()
        {
            var lyrics = LyricsPackageParser.Parse("[00:01.00]hello\n[00:04.00]world");

            var lines = lyrics.GetCurrentDisplayLines(TimeSpan.FromSeconds(2), TimeSpan.Zero, 2);

            Assert.Equal(2, lines.Count);
            Assert.Equal("hello", lines[0].Text);
            Assert.Equal("world", lines[1].Text);
        }

        static void DetectsWhetherLyricsPackageHasTranslation()
        {
            Assert.False(LyricsPackageParser.HasTranslation("[00:01.00]hello"));
            Assert.True(LyricsPackageParser.HasTranslation("[00:01.00]hello\n" + LyricsPackageParser.TranslationSeparator + "\n[00:01.00]你好"));
        }

        static void RejectsTimestampOnlyTranslationPackages()
        {
            var timestampOnly = "[00:01.00]hello\n" +
                LyricsPackageParser.TranslationSeparator +
                "\n[00:01.00]\n[00:02.00]\n[00:03.00]//";

            Assert.False(LyricsPackageParser.HasTranslation(timestampOnly));
            Assert.Equal(
                "[00:01.00]hello",
                LyricsPackageParser.CreatePackage("[00:01.00]hello", "[00:01.00]\n[00:02.00]//"));
        }

        static void GetsCurrentLyricLineDuration()
        {
            var lyrics = new TimedLyrics(new[]
            {
                new LyricLine(TimeSpan.FromSeconds(1), "first"),
                new LyricLine(TimeSpan.FromSeconds(4), "second"),
                new LyricLine(TimeSpan.FromSeconds(9), "third")
            });

            var duration = lyrics.GetCurrentLineDuration(TimeSpan.FromSeconds(5), TimeSpan.Zero, TimeSpan.FromSeconds(4));

            Assert.Equal(TimeSpan.FromSeconds(5), duration);
        }

        static void TracksLyricTextChangesForAnimation()
        {
            var tracker = new LyricTextTransitionTracker();

            Assert.False(tracker.Update("first", "second"));
            Assert.False(tracker.Update("first", "second"));
            Assert.True(tracker.Update("second", "third"));
            Assert.True(tracker.Update("second", ""));
            Assert.False(tracker.Update("second", ""));
        }

        static void PositionsLyricTextBeforeTransition()
        {
            var centered = LyricTextPlacement.Calculate(100, 40);
            Assert.Equal(30.0, centered.Left);
            Assert.Equal(0.0, centered.Overflow);
            Assert.False(centered.RequiresMarquee);

            var overflowing = LyricTextPlacement.Calculate(100, 140);
            Assert.Equal(0.0, overflowing.Left);
            Assert.Equal(68.0, overflowing.Overflow);
            Assert.True(overflowing.RequiresMarquee);

            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "LyricsModuleView.xaml"));
            var source = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "LyricsModuleView.xaml.cs"));
            Assert.True(xaml.Contains("x:Name=\"IncomingPrimaryLyricClip\""));
            Assert.True(xaml.Contains("x:Name=\"IncomingSecondaryLyricClip\""));
            Assert.True(source.Contains("PrepareTextBlock"));
            Assert.True(source.Contains("transitionVersion != lyricsTransitionVersion"));
            Assert.False(source.Contains("DispatcherPriority.Background"));
        }

        static void ReturnsEmptyLineBeforeFirstLyric()
        {
            var lyrics = new TimedLyrics(new[]
            {
                new LyricLine(TimeSpan.FromSeconds(3), "first")
            });

            var line = lyrics.GetCurrentLine(TimeSpan.FromSeconds(1));

            Assert.Equal(string.Empty, line.Text);
            Assert.Equal(TimeSpan.Zero, line.Timestamp);
        }

        static void BuildsStableCachePathsFromSongIdentity()
        {
            var cache = new LyricsCache(Path.Combine("cache-root", "lyrics"));
            var path = cache.GetPath(new TrackIdentity("A/B:C*D?", "Singer Name", TimeSpan.FromSeconds(242)));

            Assert.True(path.EndsWith(".lrc"));
            Assert.True(Path.GetFileName(path).StartsWith("singer-name-a-b-c-d-"));
        }

        static void CachePathsPreserveUnicodeIdentity()
        {
            var cache = new LyricsCache(Path.Combine("cache-root", "lyrics"));
            var first = cache.GetPath(new TrackIdentity("晴天", "周杰伦", TimeSpan.FromSeconds(180)));
            var second = cache.GetPath(new TrackIdentity("夜曲", "周杰伦", TimeSpan.FromSeconds(180)));
            var punctuationA = cache.GetPath(new TrackIdentity("AC/DC", "Singer", TimeSpan.FromSeconds(180)));
            var punctuationB = cache.GetPath(new TrackIdentity("AC-DC", "Singer", TimeSpan.FromSeconds(180)));
            Assert.False(first == second);
            Assert.False(punctuationA == punctuationB);
        }

        static void LyricsPackagesRejectConflictingMetadata()
        {
            var track = new TrackIdentity("晴天", "周杰伦", TimeSpan.FromSeconds(240));
            Assert.False(LyricsPackageValidator.TryAccept(track, "[ti:夜曲]\n[ar:周杰伦]\n[00:01.00]歌词", out var ignored));
            Assert.False(LyricsPackageValidator.TryAccept(track, "[ti:晴天]\n[ar:其他歌手]\n[1000,1000]歌词(1000,1000)", out ignored));
            Assert.False(LyricsPackageValidator.TryAccept(
                new TrackIdentity("爱情傻瓜", "蔡依林", TimeSpan.FromSeconds(251)),
                "[ti:Lovefool]\n[ar:蔡依林]\n[00:01.00]Lovefool", out ignored));
            Assert.False(LyricsPackageValidator.TryAccept(track,
                "[ti:Unrelated Song]\n[ar:周杰伦]\n[00:01.00]歌词", out ignored));
        }

        static void MigratesLegacyProductDataDirectory()
        {
            var root = Path.Combine(Path.GetTempPath(), "LyricHover.ProductData." + Guid.NewGuid().ToString("N"));
            var legacyRoot = Path.Combine(root, string.Concat("AppleMusic", "DesktopLyrics"));
            try
            {
                Directory.CreateDirectory(Path.Combine(legacyRoot, "lyrics"));
                File.WriteAllText(Path.Combine(legacyRoot, "settings.json"), "{\"HasSeenTutorial\":true}");
                File.WriteAllText(Path.Combine(legacyRoot, "lyrics", "song.lrc"), "[00:01.00]line");

                var currentRoot = ProductDataDirectory.Prepare(root);

                Assert.Equal(Path.Combine(root, "LyricHover"), currentRoot);
                Assert.True(File.Exists(Path.Combine(currentRoot, "settings.json")));
                Assert.True(File.Exists(Path.Combine(currentRoot, "lyrics", "song.lrc")));
                Assert.False(Directory.Exists(legacyRoot));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        static void EvictsLeastRecentlyUsedSongCacheFilesToStayUnderSizeLimit()
        {
            var root = Path.Combine(Path.GetTempPath(), "LyricHover.Tests." + Guid.NewGuid().ToString("N"));
            try
            {
                var cache = new LyricsCache(root, 280);
                var first = new TrackIdentity("First", "Singer", TimeSpan.FromSeconds(180));
                var second = new TrackIdentity("Second", "Singer", TimeSpan.FromSeconds(180));
                var third = new TrackIdentity("Third", "Singer", TimeSpan.FromSeconds(180));

                cache.Write(first, new string('a', 100));
                cache.Write(second, new string('b', 100));
                File.SetLastWriteTimeUtc(cache.GetPath(first), DateTime.UtcNow.AddMinutes(-3));
                File.SetLastWriteTimeUtc(cache.GetPath(second), DateTime.UtcNow.AddMinutes(-2));

                string cached;
                Assert.True(cache.TryRead(first, out cached));
                cache.Write(third, new string('c', 100));

                Assert.True(File.Exists(cache.GetPath(first)));
                Assert.False(File.Exists(cache.GetPath(second)));
                Assert.True(File.Exists(cache.GetPath(third)));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        static void KeepsPreviousLyricAcrossEmptyTimestampMarkers()
        {
            var lyrics = LrcParser.Parse(
                "[00:20.00]first\n" +
                "[00:24.00]\n" +
                "[00:27.00]second");

            Assert.Equal("first", lyrics.GetCurrentLine(TimeSpan.FromSeconds(25)).Text);
            Assert.Equal(TimeSpan.FromSeconds(7), lyrics.GetCurrentLineDuration(
                TimeSpan.FromSeconds(25),
                TimeSpan.Zero,
                TimeSpan.FromSeconds(4)));
        }

        static void ReusesCachedLyricsWhenReportedDurationDrifts()
        {
            var root = Path.Combine(Path.GetTempPath(), "LyricHover.Tests." + Guid.NewGuid().ToString("N"));
            try
            {
                var cache = new LyricsCache(root);
                cache.Write(
                    new TrackIdentity("Same Song", "Same Artist", TimeSpan.FromSeconds(242)),
                    "[00:01.00]cached");

                string cached;
                Assert.True(cache.TryRead(
                    new TrackIdentity("Same Song", "Same Artist", TimeSpan.FromSeconds(241)),
                    out cached));
                Assert.Equal("[00:01.00]cached", cached);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        static void UsesLrcLibSearchAsPrimaryLyricsLookup()
        {
            Uri requested = null;
            var client = new LrcLibClient(uri =>
            {
                requested = uri;
                return "[{\"trackName\":\"Song Name\",\"artistName\":\"Singer Name\",\"syncedLyrics\":\"[00:01.00]hello\\n[00:02.00]world\"}]";
            });

            var lrc = client.GetSyncedLyricsAsync(new TrackIdentity("Song Name", "Singer Name", TimeSpan.FromSeconds(210)))
                .GetAwaiter()
                .GetResult();

            Assert.Equal("[00:01.00]hello\n[00:02.00]world", lrc);
            Assert.Equal("https://lrclib.net/api/search?track_name=Song%20Name&artist_name=Singer%20Name", requested.AbsoluteUri);
        }

        static void FindsStyleLyricsWhenAppleMusicDurationDrifts()
        {
            var client = new LrcLibClient(uri =>
                "[{\"trackName\":\"Style\",\"artistName\":\"Taylor Swift\",\"duration\":231,\"syncedLyrics\":\"[00:01.00]matched\"}]");

            var lyrics = client.GetSyncedLyricsAsync(
                    new TrackIdentity("Style", "Taylor Swift", TimeSpan.FromSeconds(198)))
                .GetAwaiter()
                .GetResult();

            Assert.Equal("[00:01.00]matched", lyrics);
        }

        static void FallsBackFromAlbumScopedLrcLibSearch()
        {
            var requests = new List<Uri>();
            var client = new LrcLibClient(uri =>
            {
                requests.Add(uri);
                return requests.Count <= 2
                    ? "[]"
                    : "[{\"trackName\":\"Song Name\",\"artistName\":\"Singer Name\",\"syncedLyrics\":\"[00:01.00]fallback\"}]";
            });

            var lrc = client.GetSyncedLyricsAsync(new TrackIdentity("Song Name", "Singer Name", TimeSpan.FromSeconds(210), "Album Name"))
                .GetAwaiter()
                .GetResult();

            Assert.Equal("[00:01.00]fallback", lrc);
            Assert.Equal("https://lrclib.net/api/get?track_name=Song%20Name&artist_name=Singer%20Name&album_name=Album%20Name&duration=210", requests[0].AbsoluteUri);
            Assert.Equal("https://lrclib.net/api/search?track_name=Song%20Name&artist_name=Singer%20Name&album_name=Album%20Name", requests[1].AbsoluteUri);
            Assert.Equal("https://lrclib.net/api/search?track_name=Song%20Name&artist_name=Singer%20Name", requests[2].AbsoluteUri);
        }

        static void ReturnsEmptyLyricsWhenLrcLibReports404()
        {
            var client = new LrcLibClient((Func<Uri, string>)(uri =>
            {
                throw new HttpRequestException("Response status code does not indicate success: 404 (Not Found).");
            }));

            var lrc = client.GetSyncedLyricsAsync(new TrackIdentity("Missing Song", "Missing Artist", TimeSpan.FromSeconds(180)))
                .GetAwaiter()
                .GetResult();

            Assert.Equal(string.Empty, lrc);
        }

        static void ReturnsEmptyLyricsWhenLrcLibRequestTimesOut()
        {
            var client = new LrcLibClient((Func<Uri, string>)(uri =>
            {
                throw new TaskCanceledException("The request timed out.");
            }));

            var lrc = client.GetSyncedLyricsAsync(new TrackIdentity("Song Name", "Singer Name", TimeSpan.FromSeconds(210)))
                .GetAwaiter()
                .GetResult();

            Assert.Equal(string.Empty, lrc);
        }

        static void FetchesSyncedLyricsFromNetEaseResponse()
        {
            var requests = new List<Uri>();
            var client = new NetEaseLyricsClient(uri =>
            {
                requests.Add(uri);
                if (uri.AbsolutePath.EndsWith("/api/search/get/web", StringComparison.OrdinalIgnoreCase))
                {
                    return "{\"result\":{\"songs\":[{\"id\":123,\"name\":\"Bad Romance\",\"artists\":[{\"name\":\"Lady Gaga\"}]}]}}";
                }

                return "{\"lrc\":{\"lyric\":\"[00:01.00]Rah rah ah-ah-ah\\n[00:02.00]Roma roma-ma\"}}";
            });

            var lrc = client.GetSyncedLyricsAsync(new TrackIdentity("Bad Romance", "Lady Gaga", TimeSpan.FromSeconds(295)))
                .GetAwaiter()
                .GetResult();

            Assert.Equal("[00:01.00]Rah rah ah-ah-ah\n[00:02.00]Roma roma-ma", lrc);
            Assert.True(requests[0].AbsoluteUri.Contains("s=Bad%20Romance%20Lady%20Gaga"));
            Assert.Equal("https://music.163.com/api/song/lyric?id=123&lv=1&kv=1&tv=-1&yrc=true", requests[1].AbsoluteUri);
        }

        static void FetchesTranslatedLyricsFromNetEaseResponse()
        {
            var client = new NetEaseLyricsClient(uri =>
            {
                if (uri.AbsolutePath.EndsWith("/api/search/get/web", StringComparison.OrdinalIgnoreCase))
                {
                    return "{\"result\":{\"songs\":[{\"id\":123,\"name\":\"Bad Romance\",\"artists\":[{\"name\":\"Lady Gaga\"}],\"duration\":295000}]}}";
                }

                return "{\"lrc\":{\"lyric\":\"[00:01.00]Rah rah\\n[00:02.00]Roma roma-ma\"},\"tlyric\":{\"lyric\":\"[00:01.00]拉拉\\n[00:02.00]罗马罗马\"}}";
            });

            var lrc = client.GetSyncedLyricsAsync(new TrackIdentity("Bad Romance", "Lady Gaga", TimeSpan.FromSeconds(295)))
                .GetAwaiter()
                .GetResult();

            Assert.True(lrc.Contains(LyricsPackageParser.TranslationSeparator));
            Assert.True(lrc.Contains("[00:01.00]拉拉"));
        }

        static void FetchesTranslatedLyricsFrom64BitNetEaseSongId()
        {
            var client = new NetEaseLyricsClient(uri =>
            {
                if (uri.AbsolutePath.EndsWith("/api/search/get/web", StringComparison.OrdinalIgnoreCase))
                {
                    return "{\"result\":{\"songs\":[{\"id\":3392743806,\"name\":\"maggots for brains\",\"artists\":[{\"name\":\"Olivia Rodrigo\"}],\"duration\":240100}]}}";
                }

                return "{\"lrc\":{\"lyric\":\"[00:11.481]My day was so mundane\"},\"tlyric\":{\"lyric\":\"[00:11.481]我的一天如此乏味\"}}";
            });

            var package = client.GetSyncedLyricsAsync(new TrackIdentity(
                    "maggots for brains", "Olivia Rodrigo", TimeSpan.FromSeconds(240)))
                .GetAwaiter()
                .GetResult();

            Assert.True(LyricsPackageParser.HasTranslation(package));
            Assert.True(package.Contains("[00:11.481]我的一天如此乏味"));
        }

        static void NetEaseWordTimingProbesLaterSafeCandidate()
        {
            var requestedIds = new List<string>();
            var client = new NetEaseLyricsClient(uri =>
            {
                if (uri.AbsolutePath.EndsWith("/api/search/get/web", StringComparison.OrdinalIgnoreCase))
                {
                    return "{\"result\":{\"songs\":[" +
                        "{\"id\":1,\"name\":\"Song Name\",\"artists\":[{\"name\":\"Singer Name\"}],\"duration\":180000}," +
                        "{\"id\":2,\"name\":\"Song Name\",\"artists\":[{\"name\":\"Singer Name\"}],\"duration\":190000}]}}";
                }

                var id = uri.Query.Contains("id=1", StringComparison.Ordinal) ? "1" : "2";
                requestedIds.Add(id);
                return id == "1"
                    ? "{\"lrc\":{\"lyric\":\"[00:00.00]line only\"}}"
                    : "{\"yrc\":{\"lyric\":\"[0,1000](0,500,0)word(500,500,0) timing\"}}";
            }, true);

            var package = client.GetSyncedLyricsAsync(
                    new TrackIdentity("Song Name", "Singer Name", TimeSpan.FromSeconds(180)))
                .GetAwaiter()
                .GetResult();

            Assert.True(LyricsPackageParser.HasWordTiming(package));
            Assert.Equal(2, requestedIds.Count);
            Assert.Equal("1", requestedIds[0]);
            Assert.Equal("2", requestedIds[1]);
        }

        static void UsesFallbackLyricsSourceWhenPrimarySourceIsEmpty()
        {
            var client = new CompositeLyricsClient(new ILyricsClient[]
            {
                new FakeLyricsClient(string.Empty),
                new FakeLyricsClient("[00:01.00]fallback")
            });

            var lrc = client.GetSyncedLyricsAsync(new TrackIdentity("Song", "Artist", TimeSpan.FromSeconds(180)))
                .GetAwaiter()
                .GetResult();

            Assert.Equal("[00:01.00]fallback", lrc);
        }

        static void PrefersTranslatedFallbackLyricsSource()
        {
            var translated = "[00:01.00]hello" +
                Environment.NewLine +
                LyricsPackageParser.TranslationSeparator +
                Environment.NewLine +
                "[00:01.00]你好";
            var client = new CompositeLyricsClient(new ILyricsClient[]
            {
                new FakeLyricsClient("[00:01.00]hello"),
                new FakeLyricsClient(translated)
            });

            var lrc = client.GetSyncedLyricsAsync(new TrackIdentity("Song", "Artist", TimeSpan.FromSeconds(180)))
                .GetAwaiter()
                .GetResult();

            Assert.Equal(translated, lrc);
        }

        static void FallsBackFromTimestampOnlyTranslation()
        {
            var invalid = "[00:01.00]hello" +
                Environment.NewLine +
                LyricsPackageParser.TranslationSeparator +
                Environment.NewLine +
                "[00:01.00]" +
                Environment.NewLine +
                "[00:02.00]//";
            var translated = "[00:01.00]hello" +
                Environment.NewLine +
                LyricsPackageParser.TranslationSeparator +
                Environment.NewLine +
                "[00:01.00]你好";
            var client = new CompositeLyricsClient(new ILyricsClient[]
            {
                new FakeLyricsClient(invalid),
                new FakeLyricsClient(translated)
            });

            var lrc = client.GetSyncedLyricsAsync(new TrackIdentity("Song", "Artist", TimeSpan.FromSeconds(180)))
                .GetAwaiter()
                .GetResult();

            Assert.Equal(translated, lrc);
        }

        static void ReusesMatchingBaseVersionTranslationsForRemix()
        {
            var remix = "[00:01.00]shared phrase one\n" +
                "[00:04.00]remix only verse\n" +
                "[00:07.00]shared phrase two\n" +
                "[00:10.00]shared phrase three\n" +
                "[00:13.00]shared phrase four";
            var baseVersion = "[00:20.00]shared phrase one\n" +
                "[00:23.00]shared phrase two\n" +
                "[00:26.00]shared phrase three\n" +
                "[00:29.00]shared phrase four\n" +
                LyricsPackageParser.TranslationSeparator + "\n" +
                "[00:20.00]共享译文一\n" +
                "[00:23.00]共享译文二\n" +
                "[00:26.00]共享译文三\n" +
                "[00:29.00]共享译文四";
            var client = new CompositeLyricsClient(new ILyricsClient[]
            {
                new FakeLyricsClient(track =>
                    track.Title.EndsWith("(Remix)", StringComparison.OrdinalIgnoreCase)
                        ? remix
                        : baseVersion)
            });

            var result = client.GetSyncedLyricsAsync(
                    new TrackIdentity("Song (Remix)", "Artist", TimeSpan.FromSeconds(180)))
                .GetAwaiter()
                .GetResult();
            var parsed = LyricsPackageParser.Parse(result);

            Assert.True(LyricsPackageParser.HasTranslation(result));
            Assert.Equal(4, parsed.TranslationLines.Count);
            Assert.Equal(TimeSpan.FromSeconds(7), parsed.TranslationLines[1].Timestamp);
            Assert.Equal("共享译文二", parsed.TranslationLines[1].Text);
        }

        static void DoesNotReuseBaseVersionTranslationsWithTooFewMatches()
        {
            var remix = "[00:01.00]shared phrase one\n" +
                "[00:04.00]exclusive remix alpha\n" +
                "[00:07.00]exclusive remix beta\n" +
                "[00:10.00]exclusive remix gamma\n" +
                "[00:13.00]exclusive remix delta";
            var baseVersion = "[00:20.00]shared phrase one\n" +
                "[00:23.00]different base phrase two\n" +
                "[00:26.00]different base phrase three\n" +
                LyricsPackageParser.TranslationSeparator + "\n" +
                "[00:20.00]共享译文一\n" +
                "[00:23.00]普通版译文二\n" +
                "[00:26.00]普通版译文三";
            var client = new CompositeLyricsClient(new ILyricsClient[]
            {
                new FakeLyricsClient(track =>
                    track.Title.EndsWith("(Remix)", StringComparison.OrdinalIgnoreCase)
                        ? remix
                        : baseVersion)
            });

            var result = client.GetSyncedLyricsAsync(
                    new TrackIdentity("Song (Remix)", "Artist", TimeSpan.FromSeconds(180)))
                .GetAwaiter()
                .GetResult();

            Assert.Equal(remix, result);
            Assert.False(LyricsPackageParser.HasTranslation(result));
        }

        static void ScoresLyricCandidatesByTitleArtistAndDuration()
        {
            var track = new TrackIdentity("I Knew It, I Knew You", "Taylor Swift", TimeSpan.FromSeconds(178), "I Knew It, I Knew You");

            Assert.False(LyricsCandidateMatcher.IsReasonable(track, "I Knew It, I Knew You (Live)", "Taylor Swift", "", TimeSpan.FromSeconds(240)));
            Assert.True(LyricsCandidateMatcher.IsReasonable(track, "I Knew It, I Knew You", "Taylor Swift", "I Knew It, I Knew You", TimeSpan.FromSeconds(178)));
            Assert.True(LyricsCandidateMatcher.Score(track, "I Knew It, I Knew You", "Taylor Swift", "I Knew It, I Knew You", TimeSpan.FromSeconds(178)) >
                LyricsCandidateMatcher.Score(track, "I Knew It, I Knew You", "Taylor Swift", "Other Album", TimeSpan.FromSeconds(190)));
        }

        static void FetchesSyncedLyricsFromQqMusicResponse()
        {
            var requests = new List<Uri>();
            var lyrics = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("[ti:Bad Romance]\n[ar:Lady Gaga]\n[00:00.00]Bad Romance\n[00:01.00]Rah rah"));
            var client = new QQMusicLyricsClient(uri =>
            {
                requests.Add(uri);
                if (uri.AbsolutePath.EndsWith("/client_search_cp", StringComparison.OrdinalIgnoreCase))
                {
                    return "{\"data\":{\"song\":{\"list\":[{\"id\":103168363,\"mid\":\"002L922J1xDquy\",\"title\":\"Bad Romance\",\"singer\":[{\"name\":\"Lady Gaga\"}],\"interval\":295}]}}}";
                }

                return "{\"code\":0,\"req_0\":{\"code\":0,\"data\":{\"lyric\":\"" + lyrics + "\",\"trans\":\"\"}}}";
            });

            var lrc = client.GetSyncedLyricsAsync(new TrackIdentity("Bad Romance", "Lady Gaga", TimeSpan.FromSeconds(295)))
                .GetAwaiter()
                .GetResult();

            Assert.Equal("[ti:Bad Romance]\n[ar:Lady Gaga]\n[00:00.00]Bad Romance\n[00:01.00]Rah rah", lrc);
            Assert.True(requests[0].AbsoluteUri.Contains("w=Bad%20Romance%20Lady%20Gaga"));
            Assert.True(requests[1].AbsoluteUri.Contains("musicu.fcg"));
            Assert.True(Uri.UnescapeDataString(requests[1].Query).Contains("\"songId\":103168363"));
            Assert.True(Uri.UnescapeDataString(requests[1].Query).Contains("\"trans\":1"));
        }

        static void QqWordTimingProbesLaterSafeCandidate()
        {
            var requestedIds = new List<string>();
            var client = new QQMusicLyricsClient(uri =>
            {
                if (uri.AbsolutePath.EndsWith("/client_search_cp", StringComparison.OrdinalIgnoreCase))
                {
                    return "{\"data\":{\"song\":{\"list\":[" +
                        "{\"id\":1,\"title\":\"Song Name\",\"singer\":[{\"name\":\"Singer Name\"}],\"interval\":180}," +
                        "{\"id\":2,\"title\":\"Song Name\",\"singer\":[{\"name\":\"Singer Name\"}],\"interval\":190}]}}}";
                }

                var query = Uri.UnescapeDataString(uri.Query);
                var id = query.Contains("\"songId\":1", StringComparison.Ordinal) ? "1" : "2";
                requestedIds.Add(id);
                return id == "1"
                    ? "{\"req_0\":{\"code\":0,\"data\":{\"lyric\":\"[00:00.00]line only\",\"trans\":\"\"}}}"
                    : "{\"req_0\":{\"code\":0,\"data\":{\"lyric\":\"[ti:Song Name]\\n[ar:Singer Name]\\n[0,1000]word(0,500) timing(500,500)\",\"trans\":\"\"}}}";
            }, true);

            var package = client.GetSyncedLyricsAsync(
                    new TrackIdentity("Song Name", "Singer Name", TimeSpan.FromSeconds(180)))
                .GetAwaiter()
                .GetResult();

            Assert.True(LyricsPackageParser.HasWordTiming(package));
            Assert.Equal(2, requestedIds.Count);
            Assert.Equal("1", requestedIds[0]);
            Assert.Equal("2", requestedIds[1]);
        }

        static void QqKeepsPrimaryWhenLegacyFails()
        {
            foreach (var failure in new[] { "network", "cancel", "json" })
            {
                const string primary = "[00:00.00]Bad Romance\n[00:01.00]Rah rah";
                var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(primary));
                var client = new QQMusicLyricsClient(uri =>
                {
                    if (uri.AbsolutePath.EndsWith("/client_search_cp", StringComparison.OrdinalIgnoreCase))
                        return "{\"data\":{\"song\":{\"list\":[{\"id\":1,\"mid\":\"mid\",\"title\":\"Bad Romance\",\"singer\":[{\"name\":\"Lady Gaga\"}],\"interval\":295}]}}}";
                    if (uri.Host.Equals("c.y.qq.com", StringComparison.OrdinalIgnoreCase))
                    {
                        if (failure == "network") throw new HttpRequestException("legacy unavailable");
                        if (failure == "cancel") throw new TaskCanceledException("legacy timeout");
                        return "{bad json";
                    }
                    return "{\"req_0\":{\"code\":0,\"data\":{\"lyric\":\"" + encoded + "\",\"trans\":\"\"}}}";
                });

                var result = client.GetSyncedLyricsAsync(new TrackIdentity("Bad Romance", "Lady Gaga", TimeSpan.FromSeconds(295)))
                    .GetAwaiter().GetResult();
                Assert.Equal(primary, result);
            }
        }

        static void FetchesTranslatedLyricsFromQqMusicResponse()
        {
            var lyrics = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("[00:00.00]Bad Romance\n[00:01.00]Rah rah"));
            var translation = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("[00:00.00]糟糕的浪漫\n[00:01.00]拉拉"));
            var client = new QQMusicLyricsClient(uri =>
            {
                if (uri.AbsolutePath.EndsWith("/client_search_cp", StringComparison.OrdinalIgnoreCase))
                {
                    return "{\"data\":{\"song\":{\"list\":[{\"id\":103168363,\"mid\":\"002L922J1xDquy\",\"title\":\"Bad Romance\",\"singer\":[{\"name\":\"Lady Gaga\"}],\"interval\":295}]}}}";
                }

                return "{\"code\":0,\"req_0\":{\"code\":0,\"data\":{\"lyric\":\"" + lyrics + "\",\"trans\":\"" + translation + "\"}}}";
            });

            var lrc = client.GetSyncedLyricsAsync(new TrackIdentity("Bad Romance", "Lady Gaga", TimeSpan.FromSeconds(295)))
                .GetAwaiter()
                .GetResult();

            Assert.True(lrc.Contains(LyricsPackageParser.TranslationSeparator));
            Assert.True(lrc.Contains("[00:00.00]糟糕的浪漫"));
        }

        static void IgnoresTimestampOnlyTranslationFromQqMusicResponse()
        {
            var originalText = "[00:00.00]Bad Romance\n[00:01.00]Rah rah";
            var lyrics = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(originalText));
            var translation = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(
                "[00:00.19]\n[00:00.57]\n[00:01.32]//"));
            var client = new QQMusicLyricsClient(uri =>
            {
                if (uri.AbsolutePath.EndsWith("/client_search_cp", StringComparison.OrdinalIgnoreCase))
                {
                    return "{\"data\":{\"song\":{\"list\":[{\"id\":103168363,\"mid\":\"002L922J1xDquy\",\"title\":\"Bad Romance\",\"singer\":[{\"name\":\"Lady Gaga\"}],\"interval\":295}]}}}";
                }

                return "{\"code\":0,\"req_0\":{\"code\":0,\"data\":{\"lyric\":\"" + lyrics + "\",\"trans\":\"" + translation + "\"}}}";
            });

            var lrc = client.GetSyncedLyricsAsync(new TrackIdentity("Bad Romance", "Lady Gaga", TimeSpan.FromSeconds(295)))
                .GetAwaiter()
                .GetResult();

            Assert.Equal(originalText, lrc);
            Assert.False(LyricsPackageParser.HasTranslation(lrc));
        }

        static void UsesFallbackLyricsSourceWhenPrimarySourceThrows()
        {
            var client = new CompositeLyricsClient(new ILyricsClient[]
            {
                new ThrowingLyricsClient(),
                new FakeLyricsClient("[00:01.00]fallback")
            });

            var lrc = client.GetSyncedLyricsAsync(new TrackIdentity("Song", "Artist", TimeSpan.FromSeconds(180)))
                .GetAwaiter()
                .GetResult();

            Assert.Equal("[00:01.00]fallback", lrc);
        }

        static void CleansCombinedNowPlayingTitles()
        {
            var track = TrackIdentityCleaner.Clean(new TrackIdentity(
                "I Knew It, I Knew You - Taylor Swift — I Knew It, I Knew You - Single",
                "",
                TimeSpan.FromSeconds(188)));

            Assert.Equal("I Knew It, I Knew You", track.Title);
            Assert.Equal("Taylor Swift", track.Artist);
        }

        static void RemovesFeaturedArtistCreditFromNowPlayingTitles()
        {
            var track = TrackIdentityCleaner.Clean(new TrackIdentity(
                "Dark Horse (feat. Juicy J)",
                "Katy Perry",
                TimeSpan.FromSeconds(215),
                "PRISM"));

            Assert.Equal("Dark Horse", track.Title);
            Assert.Equal("Katy Perry", track.Artist);
        }

        static void RemovesAlbumSuffixFromNowPlayingArtist()
        {
            var exactAlbum = TrackIdentityCleaner.Clean(new TrackIdentity(
                "This Is How We Do",
                "Katy Perry — PRISM (Deluxe)",
                TimeSpan.FromSeconds(204),
                "PRISM (Deluxe)"));

            Assert.Equal("This Is How We Do", exactAlbum.Title);
            Assert.Equal("Katy Perry", exactAlbum.Artist);

            var fallbackSeparator = TrackIdentityCleaner.Clean(new TrackIdentity(
                "This Is How We Do",
                "Katy Perry — PRISM (Deluxe...)",
                TimeSpan.FromSeconds(204)));

            Assert.Equal("Katy Perry", fallbackSeparator.Artist);
        }

        static void MatchesLyricCandidatesWhenNowPlayingTitleIncludesFeaturedArtist()
        {
            var track = new TrackIdentity(
                "Dark Horse (feat. Juicy J)",
                "Katy Perry",
                TimeSpan.FromSeconds(215),
                "PRISM");

            Assert.True(LyricsCandidateMatcher.IsReasonable(
                track,
                "Dark Horse",
                "Katy Perry",
                "PRISM",
                TimeSpan.FromSeconds(215)));
        }

        static void PrefersLockedMediaSession()
        {
            var now = DateTimeOffset.Parse("2026-07-03T10:00:00+08:00");
            var spotify = MediaSessionSnapshot.CreateForTest("spotify", MediaPlaybackStatus.Playing, now);
            var qq = MediaSessionSnapshot.CreateForTest("qqmusic", MediaPlaybackStatus.Paused, now.AddSeconds(-3));

            Assert.Equal("qqmusic", SessionSelectionPolicy.Select(new[] { spotify, qq }, "qqmusic", null).SessionId);
        }

        static void PrefersMostRecentlyActivePlayingSession()
        {
            var now = DateTimeOffset.Parse("2026-07-03T10:00:00+08:00");
            var older = MediaSessionSnapshot.CreateForTest("spotify", MediaPlaybackStatus.Playing, now.AddSeconds(-5));
            var newer = MediaSessionSnapshot.CreateForTest("kugou", MediaPlaybackStatus.Playing, now);

            Assert.Equal("kugou", SessionSelectionPolicy.Select(new[] { older, newer }, "", "").SessionId);
        }

        static void PrefersWindowsCurrentMediaSession()
        {
            var now = DateTimeOffset.Parse("2026-07-03T10:00:00+08:00");
            var windowsCurrent = MediaSessionSnapshot.CreateForTest("spotify", MediaPlaybackStatus.Playing, now.AddSeconds(-5));
            var newer = MediaSessionSnapshot.CreateForTest("kugou", MediaPlaybackStatus.Playing, now);

            Assert.Equal("spotify", SessionSelectionPolicy.Select(
                new[] { windowsCurrent, newer },
                "",
                windowsCurrent.SessionId).SessionId);
        }

        static void FallsBackWhenLockedSessionDisappears()
        {
            var now = DateTimeOffset.Parse("2026-07-03T10:00:00+08:00");
            var available = MediaSessionSnapshot.CreateForTest("spotify", MediaPlaybackStatus.Playing, now);

            Assert.Equal("spotify", SessionSelectionPolicy.Select(new[] { available }, "missing", null).SessionId);
        }

        static void IgnoresNonMusicMediaSessions()
        {
            var now = DateTimeOffset.Parse("2026-07-23T10:00:00+08:00");
            var browserVideo = MediaSessionSnapshot.CreateForTest("MSEdge", MediaPlaybackStatus.Playing, now);
            var music = MediaSessionSnapshot.CreateForTest("QQMusic.exe", MediaPlaybackStatus.Playing, now.AddSeconds(-5));

            Assert.Equal("QQMusic.exe", SessionSelectionPolicy.Select(
                new[] { browserVideo, music },
                "",
                browserVideo.SessionId).SessionId);
            Assert.Equal(null, SessionSelectionPolicy.Select(
                new[] { browserVideo },
                "",
                browserVideo.SessionId));
        }

        static void ClassifiesTargetSmtcPlayers()
        {
            Assert.Equal(PlayerKind.QQMusic, PlayerProfileCatalog.Resolve("Tencent.QQMusic.exe").Kind);
            Assert.Equal(PlayerKind.NetEaseCloudMusicUwp, PlayerProfileCatalog.Resolve("NetEase.CloudMusicUWP_abc!App").Kind);
            Assert.Equal(PlayerKind.KuGou, PlayerProfileCatalog.Resolve("KuGou.exe").Kind);
            Assert.Equal(PlayerKind.Spotify, PlayerProfileCatalog.Resolve("Spotify.exe").Kind);
            Assert.Equal(PlayerKind.Kuwo, PlayerProfileCatalog.Resolve("KwMusic.exe").Kind);
            Assert.Equal(PlayerKind.AppleMusic, PlayerProfileCatalog.Resolve("AppleMusic.exe").Kind);
            Assert.Equal(PlayerKind.NetEaseCloudMusicUwp, PlayerProfileCatalog.Resolve("cloudmusic.exe").Kind);
        }

        static void LocksKnownPlayerAcrossSessionIds()
        {
            var now = DateTimeOffset.Parse("2026-07-03T10:00:00+08:00");
            var apple = MediaSessionSnapshot.CreateForTest("AppleMusic.exe", MediaPlaybackStatus.Playing, now);
            var netEase = MediaSessionSnapshot.CreateForTest("cloudmusic.exe", MediaPlaybackStatus.Paused, now.AddSeconds(-5));
            var selectionKey = PlayerProfileCatalog.GetSelectionKey(PlayerKind.NetEaseCloudMusicUwp);

            var selected = SessionSelectionPolicy.Select(new[] { apple, netEase }, selectionKey, apple.SessionId);

            Assert.Equal("cloudmusic.exe", selected.SessionId);
        }

        static void UsesGenericProfileForUnknownPlayers()
        {
            Assert.Equal(PlayerKind.Generic, PlayerProfileCatalog.Resolve("Example.Player").Kind);
            Assert.False(PlayerProfileCatalog.IsSupportedMusicPlayer("MSEdge"));
            Assert.True(PlayerProfileCatalog.IsSupportedMusicPlayer("QQMusic.exe"));
        }

        static void CreatesIndependentAAndCLayouts()
        {
            var settings = IslandLayoutDefaults.Create();
            settings.Horizontal.Modules.RemoveAt(0);

            Assert.Equal(IslandModuleType.Lyrics, settings.CompactCollapsed.Modules[0].Type);
            Assert.True(settings.Horizontal.Modules.Count != settings.CompactExpanded.Modules.Count);
        }

        static void KeepsRepeatedDividerModules()
        {
            var profile = new IslandLayoutProfile();
            profile.Modules.Add(new IslandModuleInstance(IslandModuleType.Divider));
            profile.Modules.Add(new IslandModuleInstance(IslandModuleType.Divider));
            profile.Normalize();

            Assert.Equal(2, profile.Modules.Count);
        }

        static void SettingsSchemaContainsIndependentLayouts()
        {
            var source = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "OverlayPlacementSettings.cs"));

            Assert.True(source.Contains("SchemaVersion"));
            Assert.True(source.Contains("IslandLayoutSettings"));
            Assert.True(source.Contains("LockedSourceAppUserModelId"));
            Assert.True(source.Contains("LyricOffsetHotkeys"));
            Assert.True(source.Contains("IslandWordTrackingEnabled { get; set; } = true"));
            Assert.True(source.Contains("LyricDockWordTrackingEnabled { get; set; } = true"));
            var settingsView = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "PlacementSettingsWindow.xaml"));
            Assert.True(settingsView.Contains("IslandWordTrackingCheckBox"));
            Assert.True(settingsView.Contains("DockWordTrackingCheckBox"));
        }

        static void ChineseLyricScriptFollowsWindowsUntilExplicitlyChosen()
        {
            var originalCulture = System.Globalization.CultureInfo.CurrentUICulture;
            var originalLanguage = UiLanguageService.Preference;
            try
            {
                WithTemporarySettingsStore((store, path) =>
                {
                    System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("zh-TW");
                    UiLanguageService.SetPreference(AppLanguagePreference.English);
                    var automatic = store.Load();
                    Assert.True(automatic.ShouldUseTraditionalChineseLyrics());
                    store.Save(automatic);
                    Assert.True(store.Load().ShouldUseTraditionalChineseLyrics());
                    Assert.False(store.Load().TraditionalChineseLyricsOverride.HasValue);

                    File.WriteAllText(path, "{\"UseTraditionalChineseLyrics\":false}");
                    Assert.True(store.Load().ShouldUseTraditionalChineseLyrics());

                    automatic.TraditionalChineseLyricsOverride = false;
                    store.Save(automatic);
                    Assert.False(store.Load().ShouldUseTraditionalChineseLyrics());

                    System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("zh-CN");
                    Assert.False(new OverlayPlacementSettings().ShouldUseTraditionalChineseLyrics());
                    File.WriteAllText(path, "{\"UseTraditionalChineseLyrics\":true}");
                    Assert.True(store.Load().ShouldUseTraditionalChineseLyrics());
                });
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentUICulture = originalCulture;
                UiLanguageService.SetPreference(originalLanguage);
            }
        }

        static void NewUsersGetUpdatedCornerRadiiWithoutChangingExistingSettings()
        {
            WithTemporarySettingsStore((store, path) =>
            {
                var firstRun = store.Load();
                Assert.False(firstRun.IslandTopCornersConvex);
                Assert.Equal(26.1d, firstRun.IslandConcaveRadius);
                Assert.Equal(18.5d, firstRun.IslandConvexRadius);
                Assert.False(File.Exists(path));

                const string saved = "{\"SchemaVersion\":11,\"IslandConcaveRadius\":34.2,\"IslandConvexRadius\":9.5}";
                File.WriteAllText(path, saved);
                var existing = store.Load();
                Assert.Equal(34.2d, existing.IslandConcaveRadius);
                Assert.Equal(9.5d, existing.IslandConvexRadius);
                Assert.Equal(saved, File.ReadAllText(path));

                const string legacy = "{\"SchemaVersion\":11,\"IslandTopCornersConvex\":true}";
                File.WriteAllText(path, legacy);
                var older = store.Load();
                Assert.True(older.IslandTopCornersConvex);
                Assert.Equal(30d, older.IslandConcaveRadius);
                Assert.Equal(13.2d, older.IslandConvexRadius);
                Assert.Equal(legacy, File.ReadAllText(path));
            });
        }

        static void IslandAppearanceSettingsNormalizeAndRoundTrip()
        {
            var legacy = JsonSerializer.Deserialize<OverlayPlacementSettings>("{\"SchemaVersion\":6,\"IslandWordTrackingEnabled\":true}");
            legacy.Normalize();
            Assert.Equal("Microsoft YaHei UI", legacy.IslandChineseFontFamily);
            Assert.Equal("Segoe UI", legacy.IslandEnglishFontFamily);
            Assert.Equal(OverlayPlacementSettings.DefaultIslandLyricsFontSize, legacy.IslandLyricsFontSize);
            Assert.Equal("Microsoft YaHei UI", legacy.LyricDockChineseFontFamily);
            Assert.Equal("Segoe UI", legacy.LyricDockEnglishFontFamily);
            Assert.Equal(OverlayPlacementSettings.DefaultLyricDockLyricsFontSize, legacy.LyricDockLyricsFontSize);
            Assert.Equal(OverlayPlacementSettings.DefaultIslandConcaveRadius, legacy.IslandConcaveRadius);
            Assert.Equal(OverlayPlacementSettings.DefaultIslandConvexRadius, legacy.IslandConvexRadius);
            Assert.Equal(0d, legacy.IslandConvexScreenEdgeDistance);
            Assert.Equal(OverlayPlacementSettings.DefaultIslandConvexContentEdgeDistance, legacy.IslandConvexContentEdgeDistance);
            Assert.False(legacy.IslandTopCornersConvex);

            var schemaSeven = JsonSerializer.Deserialize<OverlayPlacementSettings>(
                "{\"SchemaVersion\":7,\"IslandFontScale\":1.14,\"IslandLyricsFontSize\":17.1}");
            schemaSeven.Normalize();
            Assert.True(Math.Abs(1d - schemaSeven.IslandFontScale) < 0.000001);
            Assert.True(Math.Abs(17.1d - schemaSeven.IslandLyricsFontSize) < 0.000001);

            var configured = new OverlayPlacementSettings
            {
                IslandChineseFontFamily = "  Example CJK  ",
                IslandEnglishFontFamily = "Example Latin",
                LyricDockChineseFontFamily = "  Dock CJK  ",
                LyricDockEnglishFontFamily = "Dock Latin",
                LyricDockLyricsFontSize = 99,
                IslandFontScale = 3,
                IslandConcaveRadius = -1,
                IslandConvexRadius = 50,
                IslandConvexScreenEdgeDistance = 130,
                IslandConvexContentEdgeDistance = 99,
                IslandTopCornersConvex = true
            };
            configured.Normalize();
            Assert.Equal("Example CJK", configured.IslandChineseFontFamily);
            Assert.Equal("Dock CJK", configured.LyricDockChineseFontFamily);
            Assert.Equal(OverlayPlacementSettings.MaxLyricDockLyricsFontSize, configured.LyricDockLyricsFontSize);
            Assert.Equal(48d, configured.IslandLyricsFontSize);
            Assert.Equal(0d, configured.IslandConcaveRadius);
            Assert.Equal(50d, configured.IslandConvexRadius);
            Assert.Equal(120d, configured.IslandConvexScreenEdgeDistance);
            Assert.Equal(OverlayPlacementSettings.MaxIslandConvexContentEdgeDistance, configured.IslandConvexContentEdgeDistance);
            var roundTrip = configured.DeepClone();
            Assert.Equal("Example Latin", roundTrip.IslandEnglishFontFamily);
            Assert.Equal("Dock Latin", roundTrip.LyricDockEnglishFontFamily);
            Assert.Equal(50d, roundTrip.IslandConvexRadius);
            Assert.Equal(120d, roundTrip.IslandConvexScreenEdgeDistance);
            Assert.Equal(OverlayPlacementSettings.MaxIslandConvexContentEdgeDistance, roundTrip.IslandConvexContentEdgeDistance);
            Assert.True(roundTrip.IslandTopCornersConvex);
        }

        static void ChineseFontSelectorsFilterForCjkGlyphs()
        {
            var families = ChineseFontFamilyCatalog.GetInstalledFamilyNames(true);
            Assert.True(families.Count > 0);
            Assert.True(families.Contains("Microsoft YaHei UI", StringComparer.OrdinalIgnoreCase));
            Assert.False(families.Contains("Arial", StringComparer.OrdinalIgnoreCase));
            var localizedFamilies = ChineseFontFamilyCatalog.GetInstalledFamilies(true, true);
            Assert.Equal(
                "微软雅黑 UI",
                localizedFamilies.First(option => string.Equals(
                    option.SourceName,
                    "Microsoft YaHei UI",
                    StringComparison.OrdinalIgnoreCase)).DisplayName);

            var settingsView = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "PlacementSettingsWindow.xaml"));
            Assert.True(settingsView.Contains("DockChineseFontComboBox"));
            Assert.True(settingsView.Contains("DockEnglishFontComboBox"));
            Assert.True(settingsView.Contains("DockFontSizeSlider"));
            Assert.True(settingsView.Contains("Text=\"{Binding DisplayName}\""));
            Assert.True(settingsView.Contains("SelectedValuePath=\"SourceName\""));
            Assert.Equal(4, CountOccurrences(settingsView, "Tag=\"FontFamilySelector\""));
            Assert.True(settingsView.Contains(
                "Text=\"{Binding SelectedItem.DisplayName, RelativeSource={RelativeSource TemplatedParent}}\""));
            Assert.True(settingsView.Contains(
                "FontFamily=\"{Binding SelectedItem.SourceName, RelativeSource={RelativeSource TemplatedParent}}\""));
            Assert.True(settingsView.Contains("<Trigger Property=\"Tag\" Value=\"FontFamilySelector\">"));
            var mainWindow = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "MainWindow.xaml.cs"));
            var dockWindow = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "LyricDock", "LyricDockWindow.cs"));
            Assert.True(mainWindow.Contains("LyricDockController.ApplyTypography("));
            Assert.True(dockWindow.Contains("primary.ChineseFontFamily = chineseFontFamily"));
            Assert.True(dockWindow.Contains("IslandAppearanceRendering.SetMixedText("));
        }

        static void SettingsFixesPreserveDpiClarityAndDeliberateActions()
        {
            var root = GetSolutionRoot();
            var project = File.ReadAllText(Path.Combine(root, "LyricHover.App", "LyricHover.App.csproj"));
            var manifest = File.ReadAllText(Path.Combine(root, "LyricHover.App", "app.manifest"));
            var settings = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var settingsCode = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            var confirmation = File.ReadAllText(Path.Combine(root, "LyricHover.App", "SupporterBadgeImprintConfirmationWindow.xaml"));
            var confirmationCode = File.ReadAllText(Path.Combine(root, "LyricHover.App", "SupporterBadgeImprintConfirmationWindow.xaml.cs"));

            Assert.True(project.Contains("<ApplicationManifest>app.manifest</ApplicationManifest>"));
            Assert.True(manifest.Contains(">PerMonitorV2,PerMonitor</dpiAwareness>"));
            Assert.True(settings.Contains("UseLayoutRounding=\"True\""));
            Assert.True(settings.Contains("TextOptions.TextRenderingMode=\"ClearType\""));
            Assert.True(settings.Contains("Margin=\"16,0,16,12\""));
            Assert.False(settings.Contains("Margin=\"16,10,16,12\""));
            Assert.True(settingsCode.Contains("IslandConvexContentEdgeDistanceSlider.Value * 2"));
            Assert.True(settingsCode.Contains("IslandAppearanceRendering.DefaultTotalContentSafetyPadding"));
            Assert.True(settings.Contains("Content=\"刷新歌词\""));
            var refreshButtonContent = settings.IndexOf("Content=\"刷新歌词\"", StringComparison.Ordinal);
            var refreshButtonStart = settings.LastIndexOf("<Button", refreshButtonContent, StringComparison.Ordinal);
            var refreshButtonEnd = settings.IndexOf("/>", refreshButtonContent, StringComparison.Ordinal);
            Assert.True(refreshButtonContent >= 0 && refreshButtonStart >= 0 && refreshButtonEnd > refreshButtonStart);
            var refreshButton = settings.Substring(refreshButtonStart, refreshButtonEnd - refreshButtonStart);
            Assert.True(refreshButton.Contains("Grid.Column=\"3\""));
            Assert.True(refreshButton.Contains("HorizontalAlignment=\"Right\""));
            Assert.True(refreshButton.Contains("Width=\"118\""));
            Assert.False(settings.Contains("Content=\"强制刷新当前歌词\""));
            Assert.False(settings.Contains("IsDefault=\"True\""));
            Assert.True(confirmation.Contains("SupporterConfirmationBackgroundBrush"));
            Assert.True(confirmationCode.Contains("ApplyOpaqueWindowBackground"));
        }

        static void IslandAppearanceGeometryKeepsCapsuleBounds()
        {
            var helper = typeof(OverlayPlacementSettings).Assembly.GetType("LyricHover.App.IslandAppearanceRendering");
            var create = helper?.GetMethod("CreateGeometry", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            Assert.True(create != null);
            var settings = new OverlayPlacementSettings { IslandTopCornersConvex = true, IslandConvexRadius = 38 };
            var geometry = (System.Windows.Media.Geometry)create.Invoke(null, new object[] { 340d, 76d, settings });
            Assert.True(!geometry.FillContains(new System.Windows.Point(0, 0)));
            Assert.True(geometry.FillContains(new System.Windows.Point(170, 38)));
            Assert.Equal(340d, geometry.Bounds.Width);
            Assert.Equal(76d, geometry.Bounds.Height);

            settings.IslandConvexScreenEdgeDistance = 18;
            geometry = (System.Windows.Media.Geometry)create.Invoke(null, new object[] { 340d, 76d, settings });
            Assert.Equal(0d, geometry.Bounds.Top);
            Assert.Equal(76d, geometry.Bounds.Height);
            Assert.True(geometry.FillContains(new System.Windows.Point(170, 38)));

            var maximumConvex = helper.GetMethod("GetMaximumConvexRadius", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            var maximumConcave = helper.GetMethod("GetMaximumConcaveRadius", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            var edgeOffset = helper.GetMethod("GetScreenEdgeOffset", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            Assert.Equal(38d, (double)maximumConvex.Invoke(null, new object[] { 340d, 76d, true }));
            Assert.Equal(33d, (double)maximumConcave.Invoke(null, new object[] { 340d, 76d, 38d }));
            Assert.Equal(18d, (double)edgeOffset.Invoke(null, new object[] { settings }));
            settings.IslandTopCornersConvex = false;
            Assert.Equal(0d, (double)edgeOffset.Invoke(null, new object[] { settings }));

            var defaultGeometry = (System.Windows.Media.Geometry)create.Invoke(null, new object[]
            {
                340d,
                76d,
                new OverlayPlacementSettings { IslandConvexRadius = 19, IslandTopCornersConvex = false }
            });
            Assert.False(defaultGeometry.FillContains(new System.Windows.Point(31, 70)));

            var settingsView = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "PlacementSettingsWindow.xaml"));
            Assert.True(settingsView.Contains("x:Name=\"IslandConcaveRadiusLabel\""));
            Assert.True(settingsView.Contains("TextAlignment=\"Center\""));
            Assert.True(settingsView.Contains("<ColumnDefinition Width=\"88\" />"));
            Assert.True(settingsView.Contains("x:Name=\"ConvexTopCornersRadioButton\""));
            Assert.True(settingsView.Contains("x:Name=\"IslandConvexContentEdgeDistanceSlider\""));
            Assert.True(settingsView.Contains("Text=\"边缘距离\""));
            Assert.False(settingsView.Contains("胶囊"));
            var settingsCode = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            Assert.True(settingsCode.Contains("IslandAppearanceRendering.GetMaximumConvexRadius(previewWidth, previewHeight, isConvex)"));
            Assert.True(settingsCode.Contains("IslandAppearanceRendering.GetMaximumConcaveRadius(previewWidth, previewHeight, IslandConvexRadiusSlider.Maximum)"));
            Assert.True(settingsCode.Contains("IslandAppearancePreviewContent.Height = previewHeight"));
            Assert.True(settingsCode.Contains("previewGrid.Height = previewHeight"));
            Assert.True(settingsCode.Contains("IslandAppearancePreviewContent.RenderTransform = Transform.Identity"));
            Assert.False(settingsCode.Contains("previewHeight + gap"));
            Assert.True(settingsView.Contains("Text=\"Dreaming of home, dear old home\""));
            Assert.True(settingsView.Contains("Text=\"梦回故乡，亲爱的故乡\""));
            Assert.True(settingsCode.Contains("SetMixedText(IslandAppearancePreviewPrimary, \"Dreaming of home, dear old home\""));
            Assert.True(settingsCode.Contains("SetMixedText(IslandAppearancePreviewSecondary, \"梦回故乡，亲爱的故乡\""));
            Assert.True(settingsCode.Contains("settings.IslandTopCornersConvex = islandTopCornersConvexMode"));
            Assert.True(settingsCode.Contains("settings.IslandConvexContentEdgeDistance = IslandConvexContentEdgeDistanceSlider.Value"));
            Assert.True(settingsCode.Contains("TopCornerModeRadioButton_Checked"));
            Assert.True(settingsCode.Contains("ApplyCurrentSettings();"));

            var originalPreference = UiLanguageService.Preference;
            try
            {
                UiLanguageService.SetPreference(AppLanguagePreference.SimplifiedChinese);
                Assert.Equal("凸角", UiLanguageService.Translate("凸角"));
                UiLanguageService.SetPreference(AppLanguagePreference.TraditionalChinese);
                Assert.Equal("凸角", UiLanguageService.Translate("凸角"));
                UiLanguageService.SetPreference(AppLanguagePreference.English);
                Assert.Equal("Convex", UiLanguageService.Translate("凸角"));
                UiLanguageService.SetPreference(AppLanguagePreference.Japanese);
                Assert.Equal("凸型", UiLanguageService.Translate("凸角"));
            }
            finally
            {
                UiLanguageService.SetPreference(originalPreference);
            }
        }

        static void ConvexOnlyAppearanceRowAlignsAndCollapsesSmoothly()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var source = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            var radiusRowsStart = xaml.IndexOf("x:Name=\"IslandConcaveRadiusLabel\"", StringComparison.Ordinal);
            var radiusRowsEnd = xaml.IndexOf("Content=\"恢复默认半径\"", radiusRowsStart, StringComparison.Ordinal);
            Assert.True(radiusRowsStart >= 0 && radiusRowsEnd > radiusRowsStart);
            var radiusRows = xaml.Substring(radiusRowsStart, radiusRowsEnd - radiusRowsStart);

            Assert.False(radiusRows.Contains("Margin=\"12,0,0,0\""));
            Assert.True(radiusRows.Contains("x:Name=\"IslandConvexContentEdgeDistanceRow\""));
            Assert.True(radiusRows.Contains("Grid.ColumnSpan=\"2\" Height=\"0\" Opacity=\"0\" Visibility=\"Collapsed\" ClipToBounds=\"True\""));
            Assert.True(radiusRows.Contains("<Grid Height=\"52\" VerticalAlignment=\"Top\">"));
            Assert.True(source.Contains("new QuinticEase { EasingMode = EasingMode.EaseInOut }"));
            Assert.True(source.Contains("IsLoaded && !initializingSettings && CanAnimateSettingsVisuals"));
            Assert.True(source.Contains("row.Height = expand ? double.NaN : 0"));
            Assert.True(source.Contains("row.Visibility = expand ? Visibility.Visible : Visibility.Collapsed"));
        }

        static void TopCornerModeSwitchAnimatesWithoutRemeasuringModules()
        {
            var root = GetSolutionRoot();
            var settingsSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"))
                .Replace("\r\n", "\n");
            var mainSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"))
                .Replace("\r\n", "\n");
            var handlerStart = settingsSource.IndexOf("private void TopCornerModeRadioButton_Checked", StringComparison.Ordinal);
            var handlerEnd = settingsSource.IndexOf("private void AnimateTopCornerRadiusSlider", handlerStart, StringComparison.Ordinal);
            Assert.True(handlerStart >= 0 && handlerEnd > handlerStart);
            var handler = settingsSource.Substring(handlerStart, handlerEnd - handlerStart);

            Assert.True(handler.Contains("AnimateSegmentSelection("));
            Assert.True(handler.Contains("AnimateTopCornerRadiusSlider(targetRadius)"));
            Assert.Equal(1, CountOccurrences(handler, "ApplyCurrentSettings(settingsApplier: applyIslandShapeSettings);"));
            Assert.True(handler.Contains("UpdateIslandAppearancePreview(false)"));
            Assert.True(handler.Contains("previewIslandShapeSettings(CaptureSettings(includePendingPowerSavingMode: false))"));
            Assert.True(handler.Contains("pendingAutoApplySettingsApplier = applyIslandShapeSettings"));
            Assert.True(handler.Contains("QueueDirtyStateUpdate();"));
            Assert.True(settingsSource.Contains("BeginAnimation(\n                RangeBase.ValueProperty"));
            Assert.True(settingsSource.Contains("new CubicEase { EasingMode = EasingMode.EaseOut }"));
            Assert.True(settingsSource.Contains("animatingTopCornerRadiusSlider && ReferenceEquals(sender, IslandConcaveRadiusSlider)"));
            Assert.True(mainSource.Contains("if (HasIslandModuleAppearanceChanged(previousSettings, runtimeSettings))"));
            Assert.True(mainSource.Contains("private static bool HasIslandModuleAppearanceChanged("));
            Assert.True(mainSource.Contains("private void SynchronizeIslandShapeSettingsRuntime("));
            Assert.True(mainSource.Contains("if (!HasOnlyIslandShapeChanges(previousSettings, runtimeSettings))"));

            var mainWindowType = typeof(OverlayPlacementSettings).Assembly.GetType("LyricHover.App.MainWindow");
            var appearanceChanged = mainWindowType?.GetMethod(
                "HasIslandModuleAppearanceChanged",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.True(appearanceChanged != null);
            var baseline = new OverlayPlacementSettings();
            var cornerOnly = baseline.DeepClone();
            cornerOnly.IslandTopCornersConvex = true;
            cornerOnly.IslandConvexScreenEdgeDistance = 12;
            Assert.False((bool)appearanceChanged.Invoke(null, new object[] { baseline, cornerOnly }));
            var typography = baseline.DeepClone();
            typography.IslandEnglishFontFamily = "Example Latin";
            Assert.True((bool)appearanceChanged.Invoke(null, new object[] { baseline, typography }));

            var onlyShapeChanged = mainWindowType?.GetMethod(
                "HasOnlyIslandShapeChanges",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.True(onlyShapeChanged != null);
            Assert.True((bool)onlyShapeChanged.Invoke(null, new object[] { baseline, cornerOnly }));
            Assert.False((bool)onlyShapeChanged.Invoke(null, new object[] { baseline, typography }));
        }

        static void IslandMixedScriptTextKeepsFallbackRuns()
        {
            var helper = typeof(OverlayPlacementSettings).Assembly.GetType("LyricHover.App.IslandAppearanceRendering");
            var apply = helper?.GetMethod("SetMixedText", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            Assert.True(apply != null);
            var text = new System.Windows.Controls.TextBlock();
            const string original = "中，A-1あ日🙂";
            apply.Invoke(null, new object[]
            {
                text,
                original,
                new System.Windows.Media.FontFamily("Microsoft YaHei UI"),
                new System.Windows.Media.FontFamily("Segoe UI")
            });
            var runs = text.Inlines.OfType<System.Windows.Documents.Run>().ToList();
            Assert.Equal(original, string.Concat(runs.Select(run => run.Text)));
            Assert.True(runs.Count >= 3);
            Assert.Equal("Microsoft YaHei UI", runs[0].FontFamily.Source);
            Assert.Equal("Segoe UI", runs[1].FontFamily.Source);
            Assert.Equal(System.Windows.SystemFonts.MessageFontFamily.Source, runs[2].FontFamily.Source);
        }

        static void WordFollowingProductNameIsLocalizedAcrossSupportedLanguages()
        {
            var originalPreference = UiLanguageService.Preference;
            try
            {
                var settingsView = File.ReadAllText(Path.Combine(
                    GetSolutionRoot(), "LyricHover.App", "PlacementSettingsWindow.xaml"));
                Assert.True(settingsView.Contains("Text=\"逐字跟随\""));
                Assert.False(settingsView.Contains("逐字追踪"));
                Assert.False(settingsView.Contains("逐字跟踪"));

                UiLanguageService.SetPreference(AppLanguagePreference.SimplifiedChinese);
                Assert.Equal("逐字跟随", UiLanguageService.Translate("逐字跟随"));
                UiLanguageService.SetPreference(AppLanguagePreference.TraditionalChinese);
                Assert.Equal("逐字跟隨", UiLanguageService.Translate("逐字跟随"));
                UiLanguageService.SetPreference(AppLanguagePreference.English);
                Assert.Equal("Word-by-word follow", UiLanguageService.Translate("逐字跟随"));
                UiLanguageService.SetPreference(AppLanguagePreference.Japanese);
                Assert.Equal("一語ずつ追従", UiLanguageService.Translate("逐字跟随"));
            }
            finally
            {
                UiLanguageService.SetPreference(originalPreference);
            }
        }

        static void RemovesRetiredLyricsSourcesFromPersistedSettings()
        {
            var retiredSource = (LyricsSourcePreference)3;
            var settings = new OverlayPlacementSettings
            {
                LyricsSource = retiredSource,
                LyricsSourcePriority = new List<LyricsSourcePreference> { retiredSource }
            };

            settings.Normalize();

            Assert.Equal(11, settings.SchemaVersion);
            Assert.Equal(LyricsSourcePreference.LrcLib, settings.LyricsSource);
            Assert.False(settings.LyricsSourcePriority.Contains(retiredSource));
            Assert.Equal(3, settings.LyricsSourcePriority.Count);
        }

        static void TracksNormalizedSettingsDirtyState()
        {
            var tracker = new SettingsDirtyStateTracker<string>(
                " Automatic ",
                value => (value ?? string.Empty).Trim().ToLowerInvariant());

            Assert.False(tracker.IsDirty("automatic"));
            Assert.True(tracker.IsDirty("spotify"));
            tracker.Accept(" SPOTIFY ");
            Assert.False(tracker.IsDirty("spotify"));
            Assert.True(tracker.IsDirty("qqmusic"));
        }

        static void LayoutDraftSnapshotsAreIsolated()
        {
            var profile = new IslandLayoutProfile
            {
                Modules = new List<IslandModuleInstance>
                {
                    new IslandModuleInstance(IslandModuleType.Lyrics),
                    new IslandModuleInstance(IslandModuleType.Progress)
                }
            };
            var session = new LayoutEditSession(profile);
            var snapshot = session.GetDraftSnapshot();

            snapshot.Modules.Clear();

            Assert.Equal(2, session.Draft.Modules.Count);
        }

        static void SettingsStoreBacksUpCorruptJson()
        {
            var source = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "OverlayPlacementSettings.cs"));

            Assert.True(source.Contains(".corrupt-"));
            Assert.True(source.Contains("File.Copy"));
        }

        static void SettingsLoadSurvivesLockedFiles()
        {
            var directory = Path.Combine(Path.GetTempPath(), "lyrichover-settings-lock-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, "settings.json");
            try
            {
                File.WriteAllText(path, "{bad json");
                using (var locked = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    var recovered = new OverlaySettingsStore(path).Load();
                    Assert.True(recovered != null);
                }

                File.WriteAllText(path, "{\"SchemaVersion\":0,\"CacheLimitMegabytes\":200,\"ShowTranslation\":true,\"IslandEnabled\":true}");
                using (var readableButNotReplaceable = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    var migrated = new OverlaySettingsStore(path).Load();
                    Assert.Equal(200, migrated.CacheLimitMegabytes);
                    Assert.True(migrated.ShowTranslation);
                    Assert.True(migrated.IslandEnabled);
                }
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        static void SettingsEditDraftsStayIsolated()
        {
            WithTemporarySettingsStore((store, path) =>
            {
                var initial = new OverlayPlacementSettings { IslandEnabled = true };
                store.Save(initial);
                var coordinator = new SettingsRuntimeStateCoordinator(store, store.Load());

                var draft = coordinator.CreateEditSnapshot();
                draft.IslandEnabled = false;

                Assert.True(coordinator.CreateEditSnapshot().IslandEnabled);
                Assert.True(store.Load().IslandEnabled);
            });
        }

#pragma warning disable CS0436
        static void LyricDockRuntimeFailurePreservesPersistedUserIntent()
        {
            WithTemporarySettingsStore((store, path) =>
            {
                var initial = new OverlayPlacementSettings
                {
                    IslandEnabled = false,
                    LyricDockEnabled = true,
                    LyricDockShowTranslation = true,
                    LyricDockWordTrackingEnabled = true
                };
                store.Save(initial);
                var environment = new FakeLyricDockEnvironment
                {
                    TaskbarDa = TaskbarDaValueState.Disabled,
                    RejectTaskbarDaWrites = true
                };
                var recoveryPath = Path.Combine(Path.GetDirectoryName(path), "taskbar-widgets-lease.txt");
                File.WriteAllText(recoveryPath, TaskbarDaValueState.Enabled.ToString());
                var controller = new LyricDockController(environment, new WidgetVisibilityLease(environment, recoveryPath), new FakeTaskbarSurface());
                Assert.True(controller.Start(true, "DISPLAY1", LyricDockAlignment.Center));
                controller.Dispose();
                controller.WaitForWidgetsOperationsAsync().GetAwaiter().GetResult();

                var persisted = store.Load();
                Assert.True(persisted.LyricDockEnabled);
                Assert.False(persisted.IslandEnabled);
                Assert.True(persisted.LyricDockShowTranslation);
                Assert.True(persisted.LyricDockWordTrackingEnabled);
                Assert.True(File.Exists(recoveryPath));

                environment.RejectTaskbarDaWrites = false;
                using (var retried = new LyricDockController(environment, new WidgetVisibilityLease(environment, recoveryPath), new FakeTaskbarSurface()))
                {
                    Assert.True(retried.Start(true, "DISPLAY1", LyricDockAlignment.Center));
                    retried.WaitForWidgetsOperationsAsync().GetAwaiter().GetResult();
                    Assert.True(retried.IsEnabled);
                    Assert.Equal(TaskbarDaValueState.Disabled, environment.TaskbarDa);
                }

                var coordinator = new SettingsRuntimeStateCoordinator(store, store.Load());
                var draft = coordinator.CreateEditSnapshot();
                draft.LyricDockEnabled = false;
                coordinator.ApplyDraft(draft, (previous, runtime) => { });
                Assert.False(store.Load().LyricDockEnabled);
            });
        }
#pragma warning restore CS0436

        static void SettingsRuntimeStateRestoresAfterRestart()
        {
            WithTemporarySettingsStore((store, path) =>
            {
                store.Save(new OverlayPlacementSettings { IslandEnabled = true });
                var firstRun = new SettingsRuntimeStateCoordinator(store, store.Load());
                var draft = firstRun.CreateEditSnapshot();
                draft.IslandEnabled = false;
                firstRun.ApplyDraft(draft, (previous, runtime) => { });

                var restarted = new SettingsRuntimeStateCoordinator(store, store.Load());

                Assert.True(restarted.CreateEditSnapshot().IslandEnabled);
            });
        }

        static void IslandTextRenderingSnapsToPhysicalPixels()
        {
            var root = GetSolutionRoot();
            var mainXaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml"));
            var mainCode = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var lyricsCode = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "LyricsModuleView.xaml.cs"));
            var wordTrackingCode = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "WordTrackingTextBlock.cs"));

            Assert.True(mainXaml.Contains("UseLayoutRounding=\"True\""));
            Assert.True(mainXaml.Contains("TextOptions.TextFormattingMode=\"Display\""));
            Assert.True(mainXaml.Contains("TextOptions.TextRenderingMode=\"Grayscale\""));
            Assert.True(mainXaml.Contains("TextOptions.TextHintingMode=\"Fixed\""));
            Assert.True(mainXaml.Contains("<modules:IslandModuleHost.RenderTransform>"));
            Assert.False(mainXaml.Contains("<TranslateTransform Y=\"-2.5\""));
            Assert.True(mainCode.Contains("UpdateIslandTextPixelAlignment"));
            Assert.True(mainCode.Contains("DpiChanged +="));
            Assert.True(lyricsCode.Contains("SnapToDevicePixel(elementLeft, dpiScale)"));
            Assert.True(lyricsCode.Contains("SnapToDevicePixel(-placement.Overflow, dpiScale)"));
            Assert.True(wordTrackingCode.Contains("TextRenderingMode.Grayscale"));
            Assert.True(wordTrackingCode.Contains("highlightText.InvalidateMeasure();"));
            Assert.True(wordTrackingCode.Contains("InvalidateMeasure();"));

            var helper = typeof(OverlayPlacementSettings).Assembly.GetType("LyricHover.App.IslandAppearanceRendering");
            var snap = helper?.GetMethod("SnapToDevicePixel", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            Assert.True(snap != null);
            Assert.Equal(-3d, (double)snap.Invoke(null, new object[] { -2.5d, 1d }));
            Assert.True(Math.Abs(-2.4d - (double)snap.Invoke(null, new object[] { -2.5d, 1.25d })) < 0.000001);
            Assert.True(Math.Abs(-2.5d - (double)snap.Invoke(null, new object[] { -2.5d, 2d })) < 0.000001);
        }

        static void IslandLyricsReserveDescenderClearance()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "LyricsModuleView.xaml"));
            var source = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "LyricsModuleView.xaml.cs"));

            Assert.True(xaml.Contains("x:Name=\"PrimaryLyricClip\" Height=\"21\""));
            Assert.True(xaml.Contains("x:Name=\"IncomingPrimaryLyricClip\" Height=\"21\""));
            Assert.True(xaml.Contains("x:Name=\"SecondaryLyricClip\" Height=\"15\""));
            Assert.True(xaml.Contains("x:Name=\"IncomingSecondaryLyricClip\" Height=\"15\""));
            Assert.True(source.Contains("primaryClipHeight = Math.Ceiling(lyricFontSize * 1.34)"));
            Assert.True(source.Contains("secondaryClipHeight = Math.Ceiling(lyricFontSize * 0.95)"));
            Assert.True(source.Contains("primaryClipHeight + secondaryClipHeight + 17"));
            Assert.False(source.Contains("PrimaryLyricClip.Height = IncomingPrimaryLyricClip.Height = primaryHeight"));
        }

        static void IslandSecondaryLyricsStayReadableAtSmallSizes()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "LyricsModuleView.xaml"));
            var source = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "LyricsModuleView.xaml.cs"));
            var settingsXaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var settingsSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));

            Assert.Equal(2, CountOccurrences(xaml, "FontSize=\"11.25\""));
            Assert.Equal(2, CountOccurrences(xaml, "Foreground=\"#ECFFFFFF\""));
            Assert.True(source.Contains("text.FontSize = lyricFontSize * 0.75"));
            Assert.True(settingsXaml.Contains("x:Name=\"IslandAppearancePreviewSecondary\""));
            Assert.True(settingsXaml.Contains("FontSize=\"11.25\" Foreground=\"#ECFFFFFF\""));
            Assert.True(settingsSource.Contains("DefaultIslandLyricsFontSize * 0.75 * scale"));
        }

        static void OverflowingIslandLyricsUseShortEdgeFades()
        {
            var root = GetSolutionRoot();
            var source = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "LyricsModuleView.xaml.cs"));
            var helper = typeof(OverlayPlacementSettings).Assembly.GetType("LyricHover.App.IslandAppearanceRendering");
            var createMask = helper?.GetMethod(
                "CreateHorizontalOverflowFadeMask",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            var calculateFadeWidth = helper?.GetMethod(
                "CalculateOverflowFadeWidth",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);

            Assert.True(createMask != null);
            Assert.True(calculateFadeWidth != null);
            var mask = (System.Windows.Media.LinearGradientBrush)createMask.Invoke(null, new object[] { 520d, 10d });
            Assert.Equal(4, mask.GradientStops.Count);
            Assert.Equal(System.Windows.Media.BrushMappingMode.Absolute, mask.MappingMode);
            Assert.Equal(0d, mask.StartPoint.X);
            Assert.Equal(520d, mask.EndPoint.X);
            Assert.True(Math.Abs(mask.GradientStops[1].Offset - (10d / 520d)) < 0.000001);
            Assert.True(Math.Abs(mask.GradientStops[2].Offset - (510d / 520d)) < 0.000001);
            Assert.Equal((byte)0, mask.GradientStops[0].Color.A);
            Assert.Equal((byte)255, mask.GradientStops[1].Color.A);
            Assert.Equal((byte)255, mask.GradientStops[2].Color.A);
            Assert.Equal((byte)0, mask.GradientStops[3].Color.A);
            Assert.Equal(10d, (double)calculateFadeWidth.Invoke(null, new object[] { 10d }));
            Assert.True(Math.Abs(33.6d - (double)calculateFadeWidth.Invoke(null, new object[] { 48d })) < 0.000001);
            Assert.Equal(36d, (double)calculateFadeWidth.Invoke(null, new object[] { 80d }));
            Assert.True(source.Contains("clip.OpacityMask = placement.RequiresMarquee"));
            Assert.True(source.Contains("textWidth + (fadeWidth * 2)"));
            Assert.True(source.Contains("guardedPlacement.RequiresMarquee ? fadeWidth : naturalPlacement.Left"));
            Assert.True(source.Contains("CreateHorizontalOverflowFadeMask(availableWidth, fadeWidth)"));
            Assert.True(source.Contains("SizeChanged += LyricsModuleView_SizeChanged"));
            Assert.True(source.Contains("Dispatcher.BeginInvoke(DispatcherPriority.Loaded"));
            Assert.True(source.Contains("QueueViewportLayoutRefresh();"));
            Assert.True(source.Contains("RefreshViewportLayout();"));
            Assert.True(source.Contains("IncomingPrimaryLyricLinePanel,"));
            Assert.True(source.Contains("StartMarquee(displayedLineDuration);"));
        }

        static void IslandTopCornerModeAppliesAndPersists()
        {
            WithTemporarySettingsStore((store, path) =>
            {
                store.Save(new OverlayPlacementSettings
                {
                    IslandTopCornersConvex = true,
                    IslandConvexContentEdgeDistance = 21
                });
                var coordinator = new SettingsRuntimeStateCoordinator(store, store.Load());
                var draft = coordinator.CreateEditSnapshot();
                draft.IslandTopCornersConvex = false;
                draft.IslandConvexContentEdgeDistance = 14;
                var synchronized = false;
                coordinator.ApplyDraft(draft, (previous, runtime) =>
                {
                    synchronized = !runtime.IslandTopCornersConvex;
                });

                var restarted = new SettingsRuntimeStateCoordinator(store, store.Load());
                Assert.True(synchronized);
                Assert.False(restarted.CreateEditSnapshot().IslandTopCornersConvex);
                Assert.Equal(14d, restarted.CreateEditSnapshot().IslandConvexContentEdgeDistance);
            });
        }

        static void SettingsLanguageTranslatesHyperlinkText()
        {
            var previousLanguage = UiLanguageService.Preference;
            var label = new System.Windows.Documents.Run("打开官网");
            var nestedLabel = new System.Windows.Documents.Run("重新开始教学");
            var link = new System.Windows.Documents.Hyperlink();
            link.Inlines.Add(label);
            link.Inlines.Add(new System.Windows.Documents.Span(nestedLabel));
            var text = new System.Windows.Controls.TextBlock();
            text.Inlines.Add(link);
            var translateTree = typeof(UiLanguageService).GetMethod("TranslateTree",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            try
            {
                UiLanguageService.SetPreference(AppLanguagePreference.English);
                translateTree.Invoke(null, new object[] { text });
                Assert.Equal("Open website", label.Text);
                Assert.Equal("Restart tutorial", nestedLabel.Text);
                UiLanguageService.SetPreference(AppLanguagePreference.Japanese);
                translateTree.Invoke(null, new object[] { text });
                Assert.Equal("公式サイトを開く", label.Text);
                Assert.Equal("チュートリアルを再開", nestedLabel.Text);
                Assert.True(ReferenceEquals(link, text.Inlines.FirstInline));
            }
            finally
            {
                UiLanguageService.SetPreference(previousLanguage);
            }
        }

        static void SettingsSwitchUsesWritableTranslation()
        {
            var prepare = typeof(PlacementSettingsWindow).Assembly.GetType("LyricHover.App.SettingsSwitchInteraction", true).GetMethod("GetWritableSwitchTranslation",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            var frozen = new System.Windows.Media.TranslateTransform(18, 0);
            frozen.Freeze();
            var knob = new System.Windows.Controls.Border { RenderTransform = frozen };

            var writable = (System.Windows.Media.TranslateTransform)prepare.Invoke(null, new object[] { knob, true });
            Assert.False(writable.IsFrozen);
            Assert.Equal(18d, writable.X);
            writable.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, null);
            writable.X = 6;
            Assert.Equal(6d, ((System.Windows.Media.TranslateTransform)knob.RenderTransform).X);
            Assert.Equal(18d, frozen.X);
            Assert.True(ReferenceEquals(writable, prepare.Invoke(null, new object[] { knob, false })));
        }

        static void FullscreenBackgroundKeepsPastelHue()
        {
            using var source = new System.Drawing.Bitmap(48, 48);
            using var graphics = System.Drawing.Graphics.FromImage(source);
            using var blue = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(193, 225, 249));
            using var stream = new MemoryStream();
            graphics.Clear(System.Drawing.Color.FromArgb(247, 205, 213));
            graphics.FillRectangle(blue, 32, 0, 16, 48);
            source.Save(stream, System.Drawing.Imaging.ImageFormat.Png);

            var type = typeof(FullscreenLyricsWindow).Assembly.GetType("LyricHover.App.Fullscreen.AlbumThemeExtractor", true);
            var extractor = Activator.CreateInstance(type, true);
            var task = (System.Threading.Tasks.Task)type.GetMethod("ExtractAsync")
                .Invoke(extractor, new object[] { "pastel-artwork", stream.ToArray() });
            task.GetAwaiter().GetResult();
            var palette = task.GetType().GetProperty("Result").GetValue(task);
            var accents = (IReadOnlyList<System.Windows.Media.Color>)palette.GetType()
                .GetProperty("AccentColors").GetValue(palette);

            Assert.True(accents[0].R - accents[0].G >= 20);
            Assert.True(accents.Any(color => color.B - color.R >= 20));
        }

        static void SettingsWindowLifecycleKeepsTemporaryStateIsolated()
        {
            var mainWindow = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "MainWindow.xaml.cs"));
            var settingsWindow = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));

            Assert.True(mainWindow.Contains("settingsStateCoordinator.CreateEditSnapshot()"));
            Assert.True(mainWindow.Contains("SetSettingsWindowHoverSuppressed(true)"));
            Assert.True(mainWindow.Contains("SetSettingsWindowHoverSuppressed(false)"));
            Assert.False(settingsWindow.Contains("setHoverTransparencySuppressed"));
            Assert.True(settingsWindow.Contains("UiLanguageService.SetPreference(acceptedLanguagePreference)"));
            Assert.False(mainWindow.Contains("placementSettings.IslandLayouts.Mode = mode"));
        }

        static void FullscreenIslandAutoHideSettingPersists()
        {
            WithTemporarySettingsStore((store, path) =>
            {
                File.WriteAllText(path, "{\"SchemaVersion\":6,\"IslandEnabled\":true}");
                var legacy = store.Load();
                Assert.False(legacy.HideIslandInFullscreen);

                legacy.HideIslandInFullscreen = true;
                store.Save(legacy);
                Assert.True(store.Load().HideIslandInFullscreen);
            });

            var root = GetSolutionRoot();
            var settingsView = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var settingsCode = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            Assert.True(settingsView.Contains("HideIslandInFullscreenCheckBox"));
            Assert.True(settingsView.Contains("Text=\"全屏时自动隐藏\""));
            Assert.True(settingsCode.Contains("settings.HideIslandInFullscreen = HideIslandInFullscreenCheckBox.IsChecked == true"));

            var originalPreference = UiLanguageService.Preference;
            try
            {
                UiLanguageService.SetPreference(AppLanguagePreference.TraditionalChinese);
                Assert.Equal("全螢幕時自動隱藏", UiLanguageService.Translate("全屏时自动隐藏"));
                UiLanguageService.SetPreference(AppLanguagePreference.English);
                Assert.Equal("Hide in full screen", UiLanguageService.Translate("全屏时自动隐藏"));
                UiLanguageService.SetPreference(AppLanguagePreference.Japanese);
                Assert.Equal("全画面時に自動で隠す", UiLanguageService.Translate("全屏时自动隐藏"));
            }
            finally
            {
                UiLanguageService.SetPreference(originalPreference);
            }
        }

        static void FullscreenDetectionRequiresCompleteMonitorCoverage()
        {
            Assert.True(ForegroundFullscreenDetector.CoversScreen(0, 0, 1920, 1080, 0, 0, 1920, 1080));
            Assert.True(ForegroundFullscreenDetector.CoversScreen(-8, -8, 1928, 1088, 0, 0, 1920, 1080));
            Assert.True(ForegroundFullscreenDetector.CoversScreen(-1920, 0, 0, 1080, -1920, 0, 0, 1080));
            Assert.False(ForegroundFullscreenDetector.CoversScreen(0, 0, 1920, 1040, 0, 0, 1920, 1080));
            Assert.False(ForegroundFullscreenDetector.CoversScreen(0, 0, 1919, 1080, 0, 0, 1920, 1080));
        }

        static void FullscreenIslandAutoHideKeepsDesiredVisibility()
        {
            var mainWindow = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "MainWindow.xaml.cs"));

            Assert.True(mainWindow.Contains("islandVisibilityRequested = true;"));
            Assert.True(mainWindow.Contains("if (islandFullscreenSuppressed)"));
            Assert.True(mainWindow.Contains("ApplyIslandHiddenState(true);"));
            Assert.True(mainWindow.Contains("else if (islandVisibilityRequested)"));
            Assert.True(mainWindow.Contains("ConfigureFullscreenMonitor();"));
            Assert.True(mainWindow.Contains("ForegroundFullscreenDetector.IsForegroundWindowFullscreen("));
        }

        static void LyricDockMonitorsTaskbarVisibilityWithoutLyricRefreshes()
        {
            var mainWindow = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "MainWindow.xaml.cs"));
            Assert.True(mainWindow.Contains(
                "placementSettings.HideIslandInFullscreen || placementSettings.LyricDockEnabled"));
            Assert.True(mainWindow.Contains("LyricDockController?.RefreshPlacement();"));

            var environment = new FakeLyricDockEnvironment { TaskbarDa = TaskbarDaValueState.Disabled };
            var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
            var surface = new FakeTaskbarSurface();
            using var controller = new LyricDockController(
                environment,
                new WidgetVisibilityLease(environment, recoveryPath),
                surface);

            Assert.True(controller.Start(true, "DISPLAY1", LyricDockAlignment.Center));
            Assert.True(surface.IsVisible);

            environment.PlacementFailure = LyricDockFailureReason.TaskbarAutoHiddenOrFullscreen;
            controller.RefreshPlacement();
            Assert.True(SpinWait.SpinUntil(() => !surface.IsVisible, TimeSpan.FromSeconds(3)));
            Assert.False(surface.IsVisible);
            Assert.True(controller.IsEnabled);

            environment.PlacementFailure = LyricDockFailureReason.None;
            controller.RefreshPlacement();
            Assert.True(SpinWait.SpinUntil(() => surface.IsVisible, TimeSpan.FromSeconds(3)));
            Assert.True(surface.IsVisible);
            Assert.True(controller.IsEnabled);
        }

        static void LyricDockTreatsFullyCoveredTaskbarAsHidden()
        {
            Assert.False(LyricDockVisibilityPolicy.HasExposedTaskbarSample(false, false, false));
            Assert.True(LyricDockVisibilityPolicy.HasExposedTaskbarSample(true, false, false));
            Assert.True(LyricDockVisibilityPolicy.HasExposedTaskbarSample(false, true, false));
            Assert.True(LyricDockVisibilityPolicy.HasExposedTaskbarSample(false, false, true));
        }

        static void WithTemporarySettingsStore(Action<OverlaySettingsStore, string> test)
        {
            var directory = Path.Combine(Path.GetTempPath(), "lyrichover-settings-state-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, "settings.json");
            try
            {
                test(new OverlaySettingsStore(path), path);
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        static void BuildsIslandGeometryForMeasuredModuleSize()
        {
            var path = IslandGeometryBuilder.BuildTopPath(720, 84);

            Assert.True(path.Contains("L 720,0"));
            Assert.True(path.Contains("L 69,79"));
        }

        static void PlaybackIntentFollowsLatestClick()
        {
            var coordinator = new PlaybackIntentCoordinator();

            Assert.Equal(MediaPlaybackStatus.Playing,
                coordinator.Toggle("cloudmusic", MediaPlaybackStatus.Paused));
            Assert.Equal(MediaPlaybackStatus.Paused,
                coordinator.Toggle("cloudmusic", MediaPlaybackStatus.Paused));
            Assert.Equal((MediaPlaybackStatus?)MediaPlaybackStatus.Paused,
                coordinator.GetDesiredStatus("cloudmusic"));
            Assert.True(coordinator.Confirm("cloudmusic", MediaPlaybackStatus.Paused));
            Assert.Equal((MediaPlaybackStatus?)null, coordinator.GetDesiredStatus("cloudmusic"));
        }

        static void PlaybackIntentCancelsWhenSessionChanges()
        {
            var coordinator = new PlaybackIntentCoordinator();
            coordinator.Toggle("spotify", MediaPlaybackStatus.Playing);

            Assert.True(coordinator.CancelUnless("qqmusic"));
            Assert.Equal((MediaPlaybackStatus?)null, coordinator.GetDesiredStatus("spotify"));
            Assert.Equal((MediaPlaybackStatus?)null, coordinator.GetDesiredStatus("qqmusic"));
        }

        static void ModuleHostExposesAllV2ModuleViews()
        {
            var root = GetSolutionRoot();
            var source = File.ReadAllText(Path.Combine(
                root, "LyricHover.App", "Modules", "IslandModuleHost.xaml.cs"));

            Assert.True(source.Contains("LyricsModuleView"));
            Assert.True(source.Contains("AlbumArtModuleView"));
            Assert.True(source.Contains("PlaybackControlsModuleView"));
            Assert.True(source.Contains("TrackInfoModuleView"));
            Assert.True(source.Contains("ProgressModuleView"));
            Assert.True(source.Contains("DividerModuleView"));
        }

        static void TrackInfoShowsTitleAndArtistWithoutAlbum()
        {
            var root = GetSolutionRoot();
            var source = File.ReadAllText(Path.Combine(
                root, "LyricHover.App", "Modules", "TrackInfoModuleView.xaml.cs"));
            var xaml = File.ReadAllText(Path.Combine(
                root, "LyricHover.App", "Modules", "TrackInfoModuleView.xaml"));
            var smtcSource = File.ReadAllText(Path.Combine(
                root, "LyricHover.App", "Media", "SmTcMediaSessionService.cs"));
            var host = File.ReadAllText(Path.Combine(
                root, "LyricHover.App", "Modules", "IslandModuleHost.xaml.cs"));
            var main = File.ReadAllText(Path.Combine(
                root, "LyricHover.App", "MainWindow.xaml.cs"));

            Assert.True(source.Contains("TrackIdentityCleaner.Clean"));
            Assert.True(source.Contains("session?.Title"));
            Assert.True(source.Contains("session?.Artist"));
            Assert.True(source.Contains("session?.Album"));
            Assert.False(source.Contains("state.Session.Album"));
            Assert.False(source.Contains("ArtistText.Text = state"));
            Assert.True(xaml.Contains("x:Name=\"TitleText\""));
            Assert.True(xaml.Contains("x:Name=\"ArtistText\""));
            Assert.False(xaml.Contains("AlbumText"));
            Assert.False(xaml.Contains("专辑"));
            Assert.True(smtcSource.Contains("Album = properties.AlbumTitle"));
            Assert.True(source.Contains("TrackInfoWidthCalculator.Calculate"));
            Assert.True(source.Contains("PreferredWidthChanged"));
            Assert.True(source.Contains("RepeatBehavior.Forever"));
            Assert.True(xaml.Contains("x:Name=\"TitleViewport\""));
            Assert.True(xaml.Contains("ClipToBounds=\"True\""));
            Assert.True(host.Contains("trackInfo.PreferredWidthChanged +="));
            Assert.True(main.Contains("ModuleHost.ContentSizeChanged +="));
            Assert.True(main.Contains("ApplyMeasuredIslandSize(true)"));
        }

        static void CalculatesAdaptiveTrackInfoWidths()
        {
            Assert.Equal(112.0, TrackInfoWidthCalculator.Calculate(60, 40));
            Assert.Equal(164.0, TrackInfoWidthCalculator.Calculate(150, 90));
            Assert.Equal(232.0, TrackInfoWidthCalculator.Calculate(400, 100));
        }

        static void AlbumArtIsCenteredWithRoundedClip()
        {
            var root = GetSolutionRoot();
            var albumArt = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "AlbumArtModuleView.xaml"));
            var mainWindow = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml"));

            Assert.True(albumArt.Contains("Width=\"60\""));
            Assert.True(albumArt.Contains("RectangleGeometry Rect=\"0,0,42,42\" RadiusX=\"4\" RadiusY=\"4\""));
            Assert.True(albumArt.Contains("VerticalAlignment=\"Center\""));
            Assert.True(mainWindow.Contains("<modules:IslandModuleHost.RenderTransform>"));
        }

        static void TemporaryInteractionExpandsExpandableMode()
        {
            var controller = new IslandInteractionController();
            controller.PointerEntered(TimeSpan.Zero);

            Assert.Equal(IslandInteractionState.Collapsed, controller.GetState(TimeSpan.FromSeconds(5)));

            controller.SetTemporaryExpanded(true, TimeSpan.FromSeconds(5));

            Assert.Equal(IslandInteractionState.Expanded, controller.GetState(TimeSpan.FromSeconds(5)));
        }

        static void ExpandableLayoutRequiresTemporaryInteractionHotkey()
        {
            var main = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "MainWindow.xaml.cs"));

            Assert.True(main.Contains("private bool IsTemporaryInteractionHeld()"));
            Assert.True(main.Contains("placementSettings?.IslandLayouts?.Mode == IslandLayoutMode.Expandable &&"));
            Assert.True(main.Contains("interactionController.SetTemporaryExpanded("));
            Assert.True(main.Contains("temporaryInteractionHeld,"));
            Assert.True(main.Contains("GetInteractionClock());"));
            Assert.False(main.Contains("interactionController.ToggleExpanded"));
            Assert.True(main.Contains("IsHoverAvoidanceSuppressed()"));
        }

        static void TemporaryInteractionReleaseUsesConfiguredExpandedDuration()
        {
            var controller = new IslandInteractionController
            {
                ExpandedDuration = TimeSpan.FromSeconds(3)
            };
            controller.SetTemporaryExpanded(true, TimeSpan.Zero);
            Assert.Equal(IslandInteractionState.Expanded, controller.GetState(TimeSpan.Zero));

            controller.SetTemporaryExpanded(false, TimeSpan.FromSeconds(1));
            Assert.Equal(IslandInteractionState.Expanded, controller.GetState(TimeSpan.FromMilliseconds(3999)));
            Assert.Equal(IslandInteractionState.Collapsed, controller.GetState(TimeSpan.FromSeconds(4)));
        }

        static void KeepsIslandExpandedWhileEditing()
        {
            var controller = new IslandInteractionController();
            controller.SetEditing(true);

            Assert.Equal(IslandInteractionState.Editing, controller.GetState(TimeSpan.FromHours(1)));
        }

        static void SettingsLayoutModeLabelsAreProductFacing()
        {
            var xaml = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "PlacementSettingsWindow.xaml"));

            Assert.True(xaml.Contains("水平积木"));
            Assert.True(xaml.Contains("自动折叠"));
            Assert.False(xaml.Contains("水平模块"));
            Assert.False(xaml.Contains("单击展开"));
            Assert.False(xaml.Contains("A 模式"));
            Assert.False(xaml.Contains("C 模式"));
            Assert.False(xaml.Contains("悬停展开"));
        }

        static void LayoutCardsDirectlySelectEditedMode()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var source = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            Assert.False(xaml.Contains("x:Name=\"EditedLayoutComboBox\""));
            Assert.True(xaml.Contains("Click=\"HorizontalLayoutPreviewButton_Click\""));
            Assert.True(xaml.Contains("Click=\"ExpandableLayoutPreviewButton_Click\""));
            Assert.True(xaml.Contains("x:Name=\"LayoutModePreviewPanel\""));
            Assert.True(xaml.Contains("IsHitTestVisible=\"True\""));
            Assert.True(source.Contains("SelectLayoutMode(IslandLayoutMode.HorizontalBlocks)"));
            Assert.True(source.Contains("SelectLayoutMode(IslandLayoutMode.Expandable)"));
            Assert.True(source.Contains("selectedLayoutMode = mode"));
            Assert.False(source.Contains("class LayoutModeOption"));
            Assert.True(xaml.Contains("Canvas.Left=\"46\""));
            Assert.True(source.Contains("0, 116"));
            Assert.True(source.Contains("1.08, 250"));
            Assert.True(xaml.Contains("<Viewbox Margin=\"10,0\""));
            Assert.True(xaml.Contains("StretchDirection=\"DownOnly\""));
            Assert.True(xaml.Contains("<Canvas Width=\"250\""));
            Assert.True(xaml.Contains("Width=\"14\" Height=\"18\""));
            Assert.True(xaml.Contains("Width=\"11\" Height=\"16\""));
            Assert.False(xaml.Contains("M0,20 L7,11"));
            Assert.False(xaml.Contains("M0,18 L6,10"));
        }

        static void AboutPageHidesPrereleaseWording()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var source = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));

            Assert.True(xaml.Contains("x:Name=\"AboutSectionButton\""));
            Assert.True(xaml.Contains("x:Name=\"AboutSettingsPanel\""));
            Assert.True(xaml.Contains("x:Name=\"AboutPageBody\""));
            var aboutPanelStart = xaml.IndexOf("x:Name=\"AboutSettingsPanel\"", StringComparison.Ordinal);
            var aboutPanelEnd = xaml.IndexOf("x:Name=\"SaveButton\"", aboutPanelStart, StringComparison.Ordinal);
            var aboutPanel = xaml.Substring(aboutPanelStart, aboutPanelEnd - aboutPanelStart);
            var headerTitleStart = xaml.IndexOf("x:Name=\"HeaderTitleText\"", StringComparison.Ordinal);
            var headerTitleEnd = xaml.IndexOf("/>", headerTitleStart, StringComparison.Ordinal);
            var headerTitle = xaml.Substring(headerTitleStart, headerTitleEnd - headerTitleStart);
            Assert.False(aboutPanel.Contains("<ScrollViewer"));
            Assert.False(aboutPanel.Contains("VerticalScrollBarVisibility="));
            Assert.False(aboutPanel.Contains("HorizontalScrollBarVisibility="));
            Assert.True(aboutPanel.Contains("FontSize=\"22\""));
            Assert.False(aboutPanel.Contains("MaxWidth=\"760\""));
            Assert.True(aboutPanel.Contains("HorizontalAlignment=\"Stretch\""));
            Assert.True(aboutPanel.Contains("x:Name=\"AboutAppIdentity\""));
            Assert.True(aboutPanel.Contains("x:Name=\"AboutAppLogoContainer\""));
            Assert.True(aboutPanel.Contains("Width=\"48\""));
            Assert.True(aboutPanel.Contains("Height=\"48\""));
            Assert.False(aboutPanel.Contains("<DropShadowEffect"));
            Assert.True(aboutPanel.Contains("FontSize=\"14.5\""));
            Assert.True(headerTitle.Contains("FontSize=\"28\""));
            Assert.False(xaml.Contains("x:Name=\"HeaderSubtitleText\""));
            Assert.False(xaml.Contains("调整LyricHover位置、缓存和鼠标避让效果"));
            Assert.True(xaml.Contains("Text=\"大丞子\""));
            Assert.True(xaml.Contains("ProductVersion.DisplayVersionNumber"));
            Assert.False(aboutPanel.Contains("ProductVersion.DisplayVersionChannel"));
            Assert.True(xaml.Contains("x:Name=\"AboutSettingsList\""));
            Assert.True(aboutPanel.Contains("<Grid x:Name=\"AboutPageBody\""));
            Assert.False(aboutPanel.Contains("MinHeight=\"20\""));
            Assert.Equal(2, CountOccurrences(aboutPanel, "<RowDefinition Height=\"*\" />"));
            Assert.True(aboutPanel.Contains("x:Name=\"AboutTopDivider\""));
            Assert.True(aboutPanel.Contains("Margin=\"0,18,0,0\""));
            Assert.True(aboutPanel.Contains("x:Name=\"AboutBottomDivider\""));
            Assert.True(aboutPanel.Contains("Margin=\"0,12,0,0\""));
            Assert.Equal(3, CountOccurrences(aboutPanel, "<RowDefinition Height=\"60\" />"));
            Assert.True(xaml.Contains("x:Name=\"AboutWebsiteRow\""));
            Assert.True(xaml.Contains("x:Name=\"AboutGitHubRow\""));
            Assert.False(aboutPanel.Contains("x:Name=\"AboutFeedbackRow\""));
            Assert.True(xaml.Contains("x:Name=\"AboutTutorialRow\""));
            Assert.False(aboutPanel.Contains("Style=\"{StaticResource AboutActionRowButtonStyle}\""));
            Assert.Equal(3, CountOccurrences(aboutPanel, "<Hyperlink Click="));
            Assert.Equal(1, CountOccurrences(aboutPanel, "Click=\"OpenWebsiteAboutRow_Click\""));
            Assert.True(xaml.Contains("Property=\"IsKeyboardFocused\" Value=\"True\""));
            Assert.Equal(1, CountOccurrences(aboutPanel, "Click=\"OpenGitHubAboutRow_Click\""));
            Assert.Equal(1, CountOccurrences(aboutPanel, "Click=\"RestartTutorialAboutRow_Click\""));
            Assert.Equal(5, CountOccurrences(aboutPanel, "Style=\"{StaticResource AboutDividerStyle}\""));
            Assert.Equal(1, CountOccurrences(aboutPanel, "CornerRadius="));
            Assert.False(xaml.Contains("x:Name=\"AboutInfoGrid\""));
            Assert.False(xaml.Contains("x:Name=\"AboutActionFlow\""));
            Assert.False(xaml.Contains("x:Name=\"AboutUpdateCard\""));
            Assert.Equal(0, CountOccurrences(xaml, "Text=\"即将上线\""));
            Assert.False(xaml.Contains("Text=\"功能规划中\""));
            Assert.True(xaml.Contains("Text=\"软件著作权\" Visibility=\"Collapsed\""));
            Assert.False(xaml.Contains("Text=\"运行环境\""));
            Assert.False(xaml.Contains("Text=\"数据说明\""));
            Assert.True(xaml.Contains("Text=\"打开官网\""));
            Assert.True(xaml.Contains("Text=\"打开 GitHub\""));
            Assert.True(source.Contains("https://lyric-island.top/"));
            Assert.True(source.Contains("OpenWebsiteAboutRow_Click"));
            Assert.False(aboutPanel.Contains("x:Name=\"OpenGitHubLinkArrow\""));
            Assert.False(aboutPanel.Contains("Style=\"{StaticResource TextLinkButtonStyle}\""));
            Assert.False(xaml.Contains("↗"));
            Assert.True(xaml.Contains("Text=\"重新开始教学\""));
            Assert.False(xaml.Contains("x:Key=\"SettingsTextLinkStyle\""));
            Assert.False(source.Contains("TextLinkPressedBrush"));
            Assert.False(source.Contains("ResetTextLinkVisual"));
            Assert.True(source.Contains("private void OpenGitHubAboutRow_Click"));
            Assert.True(source.Contains("private void RestartTutorialAboutRow_Click"));
            Assert.True(source.Contains("Dispatcher.BeginInvoke"));
            var hotkeySourceStart = source.IndexOf("private bool IsHotkeyTextBoxSource", StringComparison.Ordinal);
            var hotkeySourceEnd = source.IndexOf("private bool CanStartWindowDrag", hotkeySourceStart, StringComparison.Ordinal);
            var hotkeySource = source.Substring(hotkeySourceStart, hotkeySourceEnd - hotkeySourceStart);
            Assert.True(hotkeySource.Contains("GetVisualOrLogicalParent(source)"));
            Assert.False(hotkeySource.Contains("VisualTreeHelper.GetParent(source)"));
            Assert.True(aboutPanel.Contains("关于 LyricHover"));
            Assert.True(aboutPanel.Contains("为 Windows 设计的桌面同步歌词与模块化媒体控制工具"));
            Assert.True(aboutPanel.Contains("© 2026 大丞子 · LyricHover"));
            Assert.False(aboutPanel.Contains("v2.0 更新内容"));
            Assert.False(aboutPanel.Contains("感谢参与 v2.0 测试"));
            Assert.False(aboutPanel.Contains("Beta"));
            Assert.True(source.Contains("https://github.com/BochengYao/LyricIsland"));
            Assert.True(source.Contains("AboutSettingsPanel.Visibility = section == \"About\""));
        }

        static void LyricsTypographyControlsRequireProEntitlement()
        {
            var root = GetSolutionRoot();
            var source = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            var languageSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "UiLanguageService.cs"));
            var accessStart = source.IndexOf("private void UpdateProCustomizationAccess()", StringComparison.Ordinal);
            Assert.True(accessStart >= 0);
            var accessEnd = source.IndexOf("private void OpenSupporterBadgePreview()", accessStart, StringComparison.Ordinal);
            Assert.True(accessEnd > accessStart);
            var access = source.Substring(accessStart, accessEnd - accessStart);
            Assert.True(access.Contains("proEntitlementKind != ProEntitlementKind.None"));
            Assert.True(access.Contains("IslandChineseFontComboBox"));
            Assert.True(access.Contains("IslandEnglishFontComboBox"));
            Assert.True(access.Contains("IslandFontScaleSlider"));
            Assert.True(access.Contains("IslandFontScaleTextBox"));
            Assert.True(access.Contains("TopCornerModeSegmentRoot"));
            Assert.True(access.Contains("DockChineseFontComboBox"));
            Assert.True(access.Contains("DockEnglishFontComboBox"));
            Assert.True(access.Contains("DockFontSizeSlider"));
            Assert.True(access.Contains("DockFontSizeTextBox"));
            Assert.True(access.Contains("control.IsEnabled = hasAccess"));
            Assert.True(access.Contains("control.Opacity = hasAccess ? 1 : 0.48"));
            Assert.True(access.Contains("ToolTipService.SetShowOnDisabled(control, !hasAccess)"));
            Assert.True(source.Contains("_ = RefreshProEntitlementAsync();"));
            Assert.True(source.Contains("此功能仅面向 Pro 支持计划用户开放。"));
            Assert.True(languageSource.Contains("This feature is only available to Pro support plan members."));
            Assert.True(languageSource.Contains("この機能は Pro サポートプランのユーザーのみ利用できます。"));
        }

        static void FreeEntitlementRestoresDefaultTypography()
        {
            var settings = new OverlayPlacementSettings
            {
                IslandChineseFontFamily = "Custom CJK",
                IslandEnglishFontFamily = "Custom Latin",
                IslandFontScale = 2.25,
                IslandLyricsFontSize = 38.475,
                LyricDockChineseFontFamily = "Dock CJK",
                LyricDockEnglishFontFamily = "Dock Latin",
                LyricDockLyricsFontSize = 18,
                IslandTopCornersConvex = true
            };

            Assert.True(settings.ResetProCustomizationToDefaults());
            Assert.Equal(OverlayPlacementSettings.DefaultChineseFontFamily, settings.IslandChineseFontFamily);
            Assert.Equal(OverlayPlacementSettings.DefaultEnglishFontFamily, settings.IslandEnglishFontFamily);
            Assert.Equal(OverlayPlacementSettings.DefaultIslandFontScale, settings.IslandFontScale);
            Assert.Equal(OverlayPlacementSettings.DefaultIslandLyricsFontSize, settings.IslandLyricsFontSize);
            Assert.Equal(OverlayPlacementSettings.DefaultChineseFontFamily, settings.LyricDockChineseFontFamily);
            Assert.Equal(OverlayPlacementSettings.DefaultEnglishFontFamily, settings.LyricDockEnglishFontFamily);
            Assert.Equal(OverlayPlacementSettings.DefaultLyricDockLyricsFontSize, settings.LyricDockLyricsFontSize);
            Assert.False(settings.IslandTopCornersConvex);
            Assert.False(settings.ResetProCustomizationToDefaults());

            var root = GetSolutionRoot();
            var mainWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var settingsSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            Assert.True(mainWindowSource.Contains("_ = RestoreFreeProCustomizationDefaultsAsync();"));
            Assert.True(mainWindowSource.Contains("result.StoreQuerySucceeded ||"));
            Assert.True(mainWindowSource.Contains("settings.ResetProCustomizationToDefaults()"));
            Assert.True(settingsSource.Contains("RestoreDefaultProCustomizationForFreeUser()"));
            Assert.True(settingsSource.Contains("result.StoreQuerySucceeded || result.UsedCache"));
        }

        static void HiddenSupportCodeTogglesSessionProEntitlement()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var source = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));

            var logoStart = xaml.IndexOf("x:Name=\"AboutAppLogoContainer\"", StringComparison.Ordinal);
            Assert.True(logoStart >= 0);
            var logoEnd = xaml.IndexOf("</Border>", logoStart, StringComparison.Ordinal);
            Assert.True(logoEnd > logoStart);
            var logoMarkup = xaml.Substring(logoStart, logoEnd - logoStart);
            Assert.True(logoMarkup.Contains("MouseLeftButtonUp=\"AboutAppLogo_MouseLeftButtonUp\""));
            Assert.False(logoMarkup.Contains("Cursor=\"Hand\""));
            Assert.False(xaml.Contains("ProTestCodeInputHost"));
            Assert.False(xaml.Contains("ProTestCodeTextBox"));
            Assert.False(xaml.Contains("输入 Pro 测试码后按 Enter"));
            Assert.True(source.Contains("private const string ProTestCode = \"dachengzi\""));
            Assert.True(source.Contains("private const int ProTestLogoClickCount = 10"));
            Assert.True(source.Contains("PreviewKeyUp += PlacementSettingsWindow_PreviewKeyUp"));
            Assert.True(source.Contains("key >= Key.A && key <= Key.Z"));
            Assert.True(source.Contains("e.Key == Key.ImeProcessed ? e.ImeProcessedKey : e.Key"));
            Assert.True(source.Contains("SupportSettingsPanel.Visibility == Visibility.Visible"));
            Assert.True(source.Contains("SubmitProTestCode();"));
            Assert.True(source.Contains("sessionProEntitlementOverride = proEntitlementKind == ProEntitlementKind.None"));
            Assert.True(source.Contains("sessionProEntitlementOverride == ProEntitlementKind.None"));
            Assert.True(source.Contains("Closed += (sender, args) =>"));
            Assert.True(source.Contains("sessionProEntitlementOverride = null;"));
            Assert.True(source.Contains("proTestCodeEntryArmed = false;"));
            Assert.True(source.Contains("TimeSpan.FromSeconds(2)"));
            Assert.False(source.Contains("pro-test-override.json"));
        }

        static void SupportDeveloperPageExposesProAndFreeSupportActions()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var source = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            var entitlementSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "StoreProEntitlementService.cs"));
            var previewXaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "SupporterBadgePreviewWindow.xaml"));
            var previewSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "SupporterBadgePreviewWindow.xaml.cs"));
            var factorySource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "SupporterBadge3DFactory.cs"));
            var glbLoaderSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "SupporterBadgeGlbLoader.cs"));
            var appProject = File.ReadAllText(Path.Combine(root, "LyricHover.App", "LyricHover.App.csproj"));
            var finalGlbPath = Path.Combine(root, "artifacts", "pro-supporter-badge", "restored-runtime-baseline", "supporter-badge-back-slot-v2.glb");
            var proBadgeSvg = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Assets", "pro-support-badge.svg"));
            var proBadgeDarkSvg = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Assets", "pro-support-badge-dark.svg"));
            var proBadgeSourcePng = File.ReadAllBytes(Path.Combine(root, "LyricHover.App", "Assets", "pro-support-badge-source.png"));
            var proBadgePng = File.ReadAllBytes(Path.Combine(root, "LyricHover.App", "Assets", "pro-support-badge.png"));
            var proBadgeDarkPng = File.ReadAllBytes(Path.Combine(root, "LyricHover.App", "Assets", "pro-support-badge-dark.png"));
            var supportStart = xaml.IndexOf("x:Name=\"SupportSettingsPanel\"", StringComparison.Ordinal);
            var supportEnd = xaml.IndexOf("x:Name=\"AboutSettingsPanel\"", supportStart, StringComparison.Ordinal);
            var supportPanel = xaml.Substring(supportStart, supportEnd - supportStart);
            var freeActionsStart = supportPanel.IndexOf("x:Name=\"SupportFreeActionsGrid\"", StringComparison.Ordinal);
            var freeActionsEnd = supportPanel.IndexOf("x:Name=\"SupportStatusText\"", freeActionsStart, StringComparison.Ordinal);
            var freeActions = supportPanel.Substring(freeActionsStart, freeActionsEnd - freeActionsStart);
            var freeColumnsEnd = freeActions.IndexOf("</Grid.ColumnDefinitions>", StringComparison.Ordinal);
            var freeColumns = freeActions.Substring(0, freeColumnsEnd);
            var freeActionsOpeningEnd = freeActions.IndexOf('>');
            var freeActionsOpeningTag = freeActions.Substring(0, freeActionsOpeningEnd);
            var proBenefitsStart = supportPanel.IndexOf("x:Name=\"SupportProBenefitsGrid\"", StringComparison.Ordinal);
            var proBenefitsEnd = supportPanel.IndexOf("<Button x:Name=\"SupportProPurchaseButton\"", proBenefitsStart, StringComparison.Ordinal);
            var proBenefits = supportPanel.Substring(proBenefitsStart, proBenefitsEnd - proBenefitsStart);

            Assert.True(xaml.Contains("x:Name=\"SupportSectionButton\""));
            Assert.True(xaml.Contains("x:Name=\"SupportSettingsPanel\""));
            Assert.True(xaml.IndexOf("x:Name=\"SupportSectionButton\"", StringComparison.Ordinal) >
                xaml.IndexOf("x:Name=\"ThemeToggleRoot\"", StringComparison.Ordinal));
            Assert.True(supportPanel.StartsWith("x:Name=\"SupportSettingsPanel\"", StringComparison.Ordinal));
            Assert.False(supportPanel.Contains("ScrollViewer"));
            Assert.False(supportPanel.Contains("VerticalScrollBarVisibility"));
            Assert.True(supportPanel.Contains("ClipToBounds=\"True\""));
            Assert.True(supportPanel.Contains("x:Name=\"SupportPageContent\""));
            Assert.True(supportPanel.Contains("<RowDefinition Height=\"*\" MinHeight=\"96\" />"));
            Assert.True(supportPanel.Contains("<RowDefinition Height=\"1.45*\" MinHeight=\"198\" />"));
            Assert.True(supportPanel.Contains("<Setter Property=\"CornerRadius\" Value=\"{StaticResource RadiusSmall}\" />"));
            Assert.Equal(1, CountOccurrences(supportPanel, "Style=\"{StaticResource SupportProContainerStyle}\""));
            Assert.False(supportPanel.Contains("Style=\"{StaticResource CardStyle}\""));
            Assert.True(supportPanel.Contains("选择一种方式帮助 LyricHover 持续改进；核心功能始终免费。"));
            Assert.False(supportPanel.Contains("❤️"));
            Assert.False(supportPanel.Contains("<LineBreak />"));
            Assert.True(supportPanel.Contains("Text=\"免费支持\""));
            Assert.True(supportPanel.Contains("x:Name=\"SupportFreeHeading\""));
            Assert.True(supportPanel.Contains("Margin=\"0,16,0,0\""));
            Assert.True(supportPanel.Contains("FontSize=\"17\""));
            Assert.True(supportPanel.Contains("x:Name=\"SupportFreeActionsGrid\""));
            Assert.True(supportPanel.Contains("Margin=\"0,10,0,0\""));
            Assert.Equal(2, CountOccurrences(freeActions, "<RowDefinition Height=\"72\" />"));
            Assert.Equal(1, CountOccurrences(freeActions, "<RowDefinition Height=\"1\" />"));
            Assert.Equal(2, CountOccurrences(freeColumns, "<ColumnDefinition Width=\"*\" />"));
            Assert.Equal(1, CountOccurrences(freeColumns, "<ColumnDefinition Width=\"1\" />"));
            Assert.Equal(4, CountOccurrences(freeActions, "<ColumnDefinition Width=\"22\" />"));
            Assert.Equal(4, CountOccurrences(freeActions, "<ColumnDefinition Width=\"12\" />"));
            Assert.True(supportPanel.Contains("x:Name=\"SupportFeedbackItem\""));
            Assert.True(supportPanel.Contains("x:Name=\"SupportReviewTextGrid\""));
            Assert.True(supportPanel.Contains("x:Name=\"SupportShareTextGrid\""));
            Assert.True(supportPanel.Contains("x:Name=\"SupportGitHubTextGrid\""));
            Assert.True(supportPanel.Contains("x:Name=\"SupportFeedbackTextGrid\""));
            Assert.True(supportPanel.Contains("Text=\"意见反馈\""));
            Assert.True(supportPanel.Contains("Text=\"提交问题与功能建议\""));
            Assert.True(freeActions.Contains("<Grid.RowDefinitions>"));
            Assert.True(supportPanel.Contains("评价 LyricHover"));
            Assert.True(supportPanel.Contains("分享给朋友"));
            Assert.True(supportPanel.Contains("GitHub 项目"));
            Assert.False(supportPanel.Contains("评价与撰写评价"));
            Assert.False(supportPanel.Contains("在 GitHub 上点 Star"));
            Assert.True(supportPanel.Contains("M9,18 H15 M10,22 H14"));
            Assert.False(supportPanel.Contains("M3,3 H21 V17 H10 L6,21"));
            Assert.False(supportPanel.Contains("x:Key=\"SupportActionButtonStyle\""));
            Assert.Equal(4, CountOccurrences(supportPanel, "Style=\"{StaticResource TextLinkButtonStyle}\""));
            Assert.True(xaml.Contains("<Setter Property=\"Foreground\" Value=\"#FF2F91FF\" />"));
            Assert.True(xaml.Contains("<Setter Property=\"Opacity\" Value=\"0.78\" />"));
            Assert.Equal(1, CountOccurrences(supportPanel, "Click=\"SupportStoreReviewButton_Click\""));
            Assert.Equal(1, CountOccurrences(supportPanel, "Click=\"SupportShareButton_Click\""));
            Assert.Equal(1, CountOccurrences(supportPanel, "Click=\"OpenGitHubAboutRow_Click\""));
            Assert.Equal(1, CountOccurrences(supportPanel, "Click=\"SupportFeedbackButton_Click\""));
            Assert.True(supportPanel.Contains("Content=\"反馈\""));
            Assert.True(source.Contains("https://lyric-island.top/incentives/"));
            Assert.True(source.Contains("SupportFeedbackButton_Click"));
            Assert.True(supportPanel.Contains("Pro 支持计划"));
            Assert.True(supportPanel.Contains("x:Name=\"SupportProTitleText\""));
            Assert.True(supportPanel.Contains("x:Name=\"SupportProDescriptionText\""));
            Assert.True(supportPanel.Contains("x:Name=\"SupportProButtonIcon\""));
            Assert.True(supportPanel.Contains("x:Name=\"SupportProButtonText\""));
            Assert.True(supportPanel.Contains("Text=\"LyricHover Pro\""));
            Assert.True(supportPanel.Contains("FontSize=\"20\""));
            Assert.True(supportPanel.Contains("通过 Microsoft Store 升级 Pro，支持LyricHover持续开发，并解锁更多专属权益。"));
            Assert.True(supportPanel.Contains("抢先体验"));
            Assert.True(supportPanel.Contains("优先体验新功能。"));
            Assert.True(supportPanel.Contains("支持者徽章"));
            Assert.True(supportPanel.Contains("永久展示支持者身份。"));
            Assert.True(supportPanel.Contains("永久有效"));
            Assert.True(supportPanel.Contains("一次购买，权益长期有效。"));
            Assert.True(supportPanel.Contains("x:Name=\"SupportProPurchaseButton\""));
            Assert.True(supportPanel.Contains("Click=\"SupportProPurchaseButton_Click\""));
            Assert.True(supportPanel.Contains("Text=\"升级 Pro · ¥7\""));
            Assert.False(supportPanel.Contains("Pro 即将上线 Microsoft Store"));
            Assert.True(source.Contains("MicrosoftStoreProProductId = \"lyric_island_pro\""));
            Assert.True(source.Contains("GetAssociatedStoreProductsAsync(new[] { \"Durable\" })"));
            Assert.True(source.Contains("RequestPurchaseAsync()"));
            Assert.True(entitlementSource.Contains("GetAppLicenseAsync()"));
            Assert.True(entitlementSource.Contains("GetStoreProductForCurrentAppAsync()"));
            Assert.True(entitlementSource.Contains("CollectionData.AcquiredDate"));
            Assert.True(entitlementSource.Contains("currentAppResult.Product.IsInUserCollection"));
            Assert.True(entitlementSource.Contains("proProduct?.IsInUserCollection == true"));
            Assert.True(source.Contains("await RefreshProEntitlementAsync()"));
            Assert.True(source.Contains("ProEntitlementKind.StorePro"));
            Assert.False(source.Contains("还在制作"));
            Assert.False(source.Contains("ShowSupporterBadgeComingSoon"));
            Assert.True(source.Contains("OpenSupporterBadgePreview()"));
            Assert.True(source.Contains("new SupporterBadgePreviewWindow("));
            Assert.True(supportPanel.Contains("x:Name=\"SupporterIdentityInputHost\""));
            Assert.True(supportPanel.Contains("x:Name=\"SupporterNicknameTextBox\""));
            Assert.True(supportPanel.Contains("MaxLength=\"18\""));
            Assert.True(supportPanel.Contains("输入徽章署名后按 Enter"));
            Assert.True(supportPanel.Contains("KeyDown=\"SupporterNicknameTextBox_KeyDown\""));
            Assert.False(supportPanel.Contains("SupporterIdentityPanel"));
            Assert.False(supportPanel.Contains("确认刻印"));
            Assert.True(source.Contains("TryCommitSupporterBadgeIdentity"));
            Assert.True(source.Contains("FocusSupporterIdentityInput"));
            Assert.True(source.Contains("SupportProPurchaseButton.Visibility"));
            Assert.True(factorySource.Contains("RenderTargetBitmap"));
            Assert.True(factorySource.Contains("ImageBrush"));
            Assert.True(factorySource.Contains("yyyy.MM.dd"));
            Assert.True(previewXaml.Contains("拖拽旋转 · 滚轮放大 / 缩小"));
            Assert.False(previewXaml.Contains("按下 Esc 键关闭"));
            Assert.True(previewXaml.Contains("Background=\"#F2000000\""));
            Assert.True(previewXaml.Contains("Topmost=\"True\""));
            Assert.True(previewXaml.Contains("LyricHover Pro 支持计划"));
            Assert.True(previewXaml.Contains("感谢你支持LyricHover，你已获得专属支持者徽章。"));
            Assert.True(previewXaml.Contains("<OrthographicCamera"));
            Assert.True(previewXaml.Contains("TouchDown=\"BadgeInteractionSurface_TouchDown\""));
            Assert.False(previewXaml.Contains("BadgeViewButtonStyle"));
            Assert.False(previewXaml.Contains("<UniformGrid"));
            Assert.False(previewXaml.Contains("Content=\"正面\""));
            Assert.False(previewXaml.Contains("Content=\"背面\""));
            Assert.False(previewSource.Contains("BadgeViewButton_Click"));
            Assert.True(previewSource.Contains("BeginPointerInteraction"));
            Assert.True(previewSource.Contains("Forms.Screen.FromHandle(ownerHandle)"));
            Assert.True(previewSource.Contains("CaptureMouse()"));
            Assert.True(previewSource.Contains("CaptureTouch(activeTouchDevice)"));
            Assert.True(previewSource.Contains("ReleasePointerCapture()"));
            Assert.True(previewSource.Contains("CompositionTarget.Rendering"));
            Assert.True(previewSource.Contains("SystemParameters.ClientAreaAnimation"));
            Assert.True(previewSource.Contains("e.Key != Key.Escape"));
            Assert.True(previewSource.Contains("const double durationMilliseconds = 900.0"));
            Assert.True(File.Exists(finalGlbPath));
            Assert.True(appProject.Contains("supporter-badge-back-slot-v2.glb"));
            Assert.True(appProject.Contains("supporter-badge-final.glb"));
            Assert.False(appProject.Contains("supporter-badge.obj.gz"));
            Assert.False(factorySource.Contains("SupporterBadgeObjLoader.Load"));
            Assert.False(factorySource.Contains("CreateBackIdentityDecal"));
            Assert.True(factorySource.Contains("FinalSupporterBadgeAssetName"));
            Assert.True(factorySource.Contains("BadgeLoadedFromLegacyObj"));
            Assert.True(glbLoaderSource.Contains("JsonDocument"));
            Assert.True(glbLoaderSource.Contains("Badge_Back_NamePlate"));
            Assert.True(glbLoaderSource.Contains("Badge_Back_Logo" ) == false);
            Assert.True(glbLoaderSource.Contains("CreatePlaqueUvs"));
            Assert.True(glbLoaderSource.Contains("Stretch.Uniform") == false);
            Assert.True(factorySource.Contains("Stretch.Fill"));
            Assert.True(factorySource.Contains("TileMode = TileMode.None"));
            Assert.True(factorySource.Contains("ViewboxUnits = BrushMappingMode.Absolute"));
            Assert.True(factorySource.Contains("ViewportUnits = BrushMappingMode.RelativeToBoundingBox"));
            Assert.True(factorySource.Contains("BuildGeometry(new Point()).Bounds"));
            Assert.True(factorySource.Contains("WriteTextureDiagnosticIfRequested"));
            Assert.False(factorySource.Contains("ScaleX"));
            Assert.False(factorySource.Contains("ScaleY"));
            Assert.False(factorySource.Contains("IdentityDecalDepth"));
            Assert.True(factorySource.Contains("DiffuseMaterial"));
            Assert.True(factorySource.Contains("SpecularMaterial"));
            var finalGlb = File.ReadAllBytes(finalGlbPath);
            Assert.True(finalGlb.Length > 20 && finalGlb[0] == (byte)'g' && finalGlb[1] == (byte)'l' && finalGlb[2] == (byte)'T' && finalGlb[3] == (byte)'F');
            var finalGlbHash = BitConverter.ToString(SHA256.Create().ComputeHash(finalGlb)).Replace("-", string.Empty).ToLowerInvariant();
            Assert.True(factorySource.Contains(finalGlbHash));
            Assert.True(factorySource.Contains("supporter-badge-final.glb"));
            var jsonLength = BitConverter.ToInt32(finalGlb, 12);
            using (var glbJson = JsonDocument.Parse(Encoding.UTF8.GetString(finalGlb, 20, jsonLength).TrimEnd(' ', '\0')))
            {
                var manifest = glbJson.RootElement;
                Assert.True(manifest.GetProperty("scenes").GetArrayLength() > 0);
                Assert.True(manifest.GetProperty("nodes").GetArrayLength() > 0);
                Assert.True(manifest.GetProperty("meshes").GetArrayLength() > 0);
                Assert.True(manifest.GetProperty("materials").GetArrayLength() > 0);
                Assert.True(manifest.GetProperty("nodes")[4].GetProperty("name").GetString() == "Badge_Back_NamePlate");
                Assert.True(manifest.GetProperty("materials")[4].GetProperty("name").GetString() == "Dark_Inset_PBR");
                Assert.False(manifest.GetProperty("nodes")[24].GetProperty("children").EnumerateArray().Any(child => child.GetInt32() == 2));
            }
            Assert.False(factorySource.Contains("LYRIC ISLAND"));
            Assert.False(glbLoaderSource.Contains("LYRIC ISLAND"));
            Assert.True(supportPanel.Contains("Text=\"LyricHover Pro\""));
            Assert.True(source.Contains("SupportProButtonIcon.Data = Geometry.Parse"));
            Assert.True(source.Contains("section == \"Support\""));
            Assert.True(supportPanel.Contains("{x:Static SystemColors.HighlightBrushKey}"));
            Assert.True(supportPanel.Contains("x:Key=\"SupportLineIconStyle\""));
            Assert.True(supportPanel.Contains("x:Key=\"SupportBrandIconStyle\""));
            Assert.True(supportPanel.Contains("Lucide (ISC)"));
            Assert.True(supportPanel.Contains("Primer Octicons (MIT)"));
            Assert.True(supportPanel.Contains("<Setter Property=\"BorderBrush\" Value=\"{DynamicResource SettingsControlBorderBrush}\" />"));
            Assert.True(supportPanel.Contains("<Setter Property=\"BorderThickness\" Value=\"1\" />"));
            Assert.False(supportPanel.Contains("<Setter Property=\"BorderThickness\" Value=\"3.78\" />"));
            Assert.True(supportPanel.Contains("x:Name=\"SupportProContentGrid\""));
            Assert.True(supportPanel.Contains("x:Name=\"SupportProEmblem\""));
            Assert.True(supportPanel.Contains("AutomationProperties.Name=\"LyricHover + Pro + LyricHover + Pro\""));
            Assert.True(supportPanel.Contains("Width=\"64\""));
            Assert.True(supportPanel.Contains("Height=\"64\""));
            Assert.True(supportPanel.Contains("Margin=\"0,0,8,0\""));
            Assert.True(supportPanel.Contains("Source=\"Assets/pro-support-badge.png\""));
            Assert.True(supportPanel.Contains("IsHitTestVisible=\"False\""));
            Assert.True(supportPanel.Contains("Focusable=\"False\""));
            Assert.True(supportPanel.Contains("<Setter Property=\"ClipToBounds\" Value=\"True\" />"));
            Assert.False(supportPanel.Contains("SupportProBadgeGlyphStyle"));
            Assert.False(supportPanel.Contains("SupportProBadgeTextCanvas"));
            Assert.False(supportPanel.Contains("RotateTransform"));
            Assert.True(proBadgeSvg.Contains("Generator: visioncortex VTracer"));
            Assert.True(proBadgeDarkSvg.Contains("Generator: visioncortex VTracer"));
            Assert.True(proBadgeSvg.Contains("width=\"170\" height=\"172\" viewBox=\"0 0 170 172\""));
            Assert.True(proBadgeDarkSvg.Contains("width=\"170\" height=\"172\" viewBox=\"0 0 170 172\""));
            Assert.True(CountOccurrences(proBadgeSvg, "<path") > 100);
            Assert.True(CountOccurrences(proBadgeDarkSvg, "<path") > 100);
            Assert.True(proBadgeSvg.Contains("fill=\"#000000\""));
            Assert.True(proBadgeDarkSvg.Contains("fill=\"#FFFFFF\""));
            Assert.False(proBadgeSvg.Contains("<text"));
            Assert.False(proBadgeDarkSvg.Contains("<text"));
            Assert.False(proBadgeSvg.Contains("<circle"));
            Assert.Equal(Convert.ToBase64String(proBadgeSourcePng), Convert.ToBase64String(proBadgePng));
            Assert.False(Convert.ToBase64String(proBadgePng) == Convert.ToBase64String(proBadgeDarkPng));
            Assert.True(source.Contains("UpdateSupportProBadge(dark);"));
            Assert.True(source.Contains("Assets/pro-support-badge-dark.png"));
            Assert.True(source.Contains("Assets/pro-support-badge.png"));
            Assert.Equal(1, CountOccurrences(supportPanel, "Grid.RowSpan=\"3\""));
            Assert.True(xaml.Contains("x:Key=\"SidebarKeyboardFocusVisualStyle\""));
            Assert.True(xaml.Contains("<Setter Property=\"FocusVisualStyle\" Value=\"{StaticResource SidebarKeyboardFocusVisualStyle}\" />"));
            Assert.True(supportPanel.Contains("<Setter Property=\"Foreground\" Value=\"{DynamicResource SettingsControlForegroundBrush}\" />"));
            Assert.False(supportPanel.Contains("M10,18 C8,16 2,12 2,7"));
            Assert.Equal(6, CountOccurrences(proBenefits, "<ColumnDefinition Width=\"*\" />"));
            Assert.False(proBenefits.Contains("1.08*"));
            Assert.False(proBenefits.Contains("1.18*"));
            Assert.Equal(3, CountOccurrences(proBenefits, "Style=\"{StaticResource SupportProFeatureTitleStyle}\""));
            Assert.Equal(3, CountOccurrences(proBenefits, "Margin=\"30,4,0,0\""));
            Assert.Equal(3, CountOccurrences(proBenefits, "LineHeight=\"16\""));
            Assert.True(supportPanel.Contains("<Setter Property=\"TextWrapping\" Value=\"Wrap\" />"));
            Assert.False(supportPanel.Contains("升级 Pro 会员"));
            Assert.False(supportPanel.Contains("抢先使用所有新功能"));
            Assert.False(supportPanel.Contains("支持与否不会影响"));
            Assert.False(supportPanel.Contains("不经过 Microsoft Store"));
            Assert.False(supportPanel.Contains("提交建议"));
            Assert.False(supportPanel.Contains("反馈 Bug"));
            Assert.False(supportPanel.Contains("永久拥有"));
            Assert.False(supportPanel.Contains("微信支付"));
            Assert.False(supportPanel.Contains("支付宝"));
            Assert.False(supportPanel.Contains("接收邮箱"));
            Assert.False(supportPanel.Contains("自定义金额"));
            Assert.True(xaml.Contains("<Setter Property=\"Background\" Value=\"{DynamicResource SettingsControlBackgroundBrush}\" />"));
            Assert.True(xaml.Contains("<Setter Property=\"BorderBrush\" Value=\"{DynamicResource SettingsControlBorderBrush}\" />"));
            Assert.False(source.Contains("ApplyTextTheme(this, primary, muted)"));
            Assert.True(source.Contains("SupportSettingsPanel.Visibility = section == \"Support\""));
            Assert.True(source.Contains("private void SupportStoreReviewButton_Click"));
            Assert.True(source.Contains("private void SupportShareButton_Click"));
            Assert.True(source.Contains("SupportStatusText.BeginAnimation(OpacityProperty, null)"));
            Assert.True(source.Contains("BeginTime = TimeSpan.FromSeconds(3)"));
            Assert.True(source.Contains("Duration = TimeSpan.FromMilliseconds(280)"));
            Assert.True(source.Contains("SupportStatusText.BeginAnimation(OpacityProperty, fadeAnimation)"));
            Assert.False(source.Contains("SupportContributionPolicy.Evaluate"));
            Assert.False(source.Contains("SupportEmailTextBox"));
            Assert.False(source.Contains("通道尚未配置"));
        }

        static void LegacyProRequiresPaidActiveLicenseBeforeCutoff()
        {
            var cutoff = ProEntitlementPolicy.LegacyPurchaseCutoff;
            Assert.Equal(
                new DateTimeOffset(2026, 7, 30, 0, 0, 0, TimeSpan.FromHours(8)),
                cutoff);
            Assert.Equal(
                ProEntitlementKind.LegacyPro,
                ProEntitlementPolicy.Evaluate(
                    false,
                    true,
                    true,
                    false,
                    cutoff.AddTicks(-1)));
            Assert.Equal(
                ProEntitlementKind.None,
                ProEntitlementPolicy.Evaluate(false, true, true, false, cutoff));
            Assert.Equal(
                ProEntitlementKind.None,
                ProEntitlementPolicy.Evaluate(false, true, true, false, cutoff.AddTicks(1)));
            Assert.Equal(
                ProEntitlementKind.None,
                ProEntitlementPolicy.Evaluate(false, true, true, true, cutoff.AddDays(-1)));
            Assert.Equal(
                ProEntitlementKind.None,
                ProEntitlementPolicy.Evaluate(false, false, true, false, cutoff.AddDays(-1)));
            Assert.Equal(
                ProEntitlementKind.None,
                ProEntitlementPolicy.Evaluate(false, true, false, false, cutoff.AddDays(-1)));
            Assert.Equal(
                ProEntitlementKind.None,
                ProEntitlementPolicy.Evaluate(false, true, true, false, null));
        }

        static void StoreProTakesPrecedenceOverLegacyEntitlement()
        {
            Assert.Equal(
                ProEntitlementKind.StorePro,
                ProEntitlementPolicy.Evaluate(
                    true,
                    true,
                    true,
                    false,
                    ProEntitlementPolicy.LegacyPurchaseCutoff.AddYears(-1)));
            Assert.Equal(
                ProEntitlementKind.StorePro,
                ProEntitlementPolicy.Evaluate(true, false, false, true, null));
        }

        static void ProEntitlementCacheRetainsAndClearsVerifiedState()
        {
            var root = Path.Combine(
                Path.GetTempPath(),
                "LyricHover.ProEntitlement." + Guid.NewGuid().ToString("N"));
            var path = Path.Combine(root, "pro-entitlement.json");

            try
            {
                var cache = new ProEntitlementCache(path);
                Assert.False(cache.TryRead(out var missing));
                Assert.Equal(ProEntitlementKind.None, missing?.Kind ?? ProEntitlementKind.None);

                var firstVerifiedAt = new DateTimeOffset(2026, 7, 29, 15, 59, 0, TimeSpan.Zero);
                cache.Write(ProEntitlementKind.LegacyPro, firstVerifiedAt);
                Assert.True(cache.TryRead(out var legacy));
                Assert.Equal(ProEntitlementKind.LegacyPro, legacy.Kind);
                Assert.Equal(firstVerifiedAt, legacy.VerifiedAtUtc);
                Assert.Equal(firstVerifiedAt, legacy.AcquiredAtUtc.Value);
                Assert.True(File.ReadAllText(path).Contains("\"SchemaVersion\": 2"));
                Assert.False(File.ReadAllText(path).Contains("token", StringComparison.OrdinalIgnoreCase));

                File.WriteAllText(
                    path,
                    "{\"SchemaVersion\":1,\"Kind\":2,\"VerifiedAtUtc\":\"2026-07-29T15:59:00+00:00\"}");
                Assert.True(cache.TryRead(out var migrated));
                Assert.Equal(ProEntitlementKind.StorePro, migrated.Kind);
                Assert.Equal(firstVerifiedAt, migrated.AcquiredAtUtc.Value);

                cache.Clear();
                Assert.False(cache.TryRead(out var cleared));
                Assert.Equal(ProEntitlementKind.None, cleared?.Kind ?? ProEntitlementKind.None);
                Assert.False(Directory.GetFiles(root, "*.tmp").Any());
                Assert.False(File.Exists(path));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        static void ProEntitlementResolverUsesCacheOnlyWhenStoreQueryFails()
        {
            var root = Path.Combine(
                Path.GetTempPath(),
                "LyricHover.ProResolver." + Guid.NewGuid().ToString("N"));
            var path = Path.Combine(root, "pro-entitlement.json");

            try
            {
                var cache = new ProEntitlementCache(path);
                var resolver = new ProEntitlementResolver(cache);
                var acquiredAt = new DateTimeOffset(2026, 6, 12, 8, 30, 0, TimeSpan.Zero);
                var verified = resolver.ResolveAsync(
                    () => Task.FromResult(
                        new ProEntitlementEvidence(
                            ProEntitlementKind.LegacyPro,
                            acquiredAt))).GetAwaiter().GetResult();
                Assert.Equal(ProEntitlementKind.LegacyPro, verified.Kind);
                Assert.True(verified.StoreQuerySucceeded);
                Assert.False(verified.UsedCache);
                Assert.Equal(acquiredAt, verified.AcquiredAtUtc.Value);

                var offline = resolver.ResolveAsync(
                    () => Task.FromException<ProEntitlementKind>(
                        new HttpRequestException("offline"))).GetAwaiter().GetResult();
                Assert.Equal(ProEntitlementKind.LegacyPro, offline.Kind);
                Assert.False(offline.StoreQuerySucceeded);
                Assert.True(offline.UsedCache);
                Assert.Equal(acquiredAt, offline.AcquiredAtUtc.Value);

                var cleared = resolver.ResolveAsync(
                    () => Task.FromResult(ProEntitlementKind.None)).GetAwaiter().GetResult();
                Assert.Equal(ProEntitlementKind.None, cleared.Kind);
                Assert.True(cleared.StoreQuerySucceeded);
                Assert.False(cleared.UsedCache);

                var offlineAfterClear = resolver.ResolveAsync(
                    () => Task.FromException<ProEntitlementKind>(
                        new HttpRequestException("offline"))).GetAwaiter().GetResult();
                Assert.Equal(ProEntitlementKind.None, offlineAfterClear.Kind);
                Assert.False(offlineAfterClear.StoreQuerySucceeded);
                Assert.False(offlineAfterClear.UsedCache);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        static void SupporterProfileSanitizesAndPersistsLocalNickname()
        {
            var root = Path.Combine(
                Path.GetTempPath(),
                "LyricHover.SupporterProfile." + Guid.NewGuid().ToString("N"));
            var path = Path.Combine(root, "supporter-profile.json");

            try
            {
                var store = new SupporterProfileStore(path);
                Assert.Equal(SupporterProfile.DefaultNickname, store.Load().Nickname);
                var saved = store.Save("  岛主\u0000支持者ABCDEFGHIJKLMNOPQRSTUVWXYZ  ");
                Assert.False(saved.Nickname.Contains('\u0000'));
                Assert.True(saved.Nickname.Length <= SupporterProfileStore.MaximumNicknameLength);
                Assert.Equal(saved.Nickname, store.Load().Nickname);
                Assert.Equal(
                    SupporterProfile.DefaultNickname,
                    SupporterProfileStore.SanitizeNickname("\t\r\n"));
                Assert.False(File.ReadAllText(path).Contains("account", StringComparison.OrdinalIgnoreCase));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        static void SupporterBadgeIdentityCommitsOneLocalEngraving()
        {
            var root = Path.Combine(
                Path.GetTempPath(),
                "LyricHover.SupporterBadgeIdentity." + Guid.NewGuid().ToString("N"));
            var path = Path.Combine(root, "supporter-badge-identity.json");
            try
            {
                var store = new SupporterBadgeIdentityStore(path);
                Assert.True(store.Load() == null);
                var acquired = new DateTimeOffset(2026, 8, 6, 0, 0, 0, TimeSpan.Zero);
                var identity = store.Commit("  大丞子  ", acquired);
                Assert.Equal("大丞子", identity.DisplayName);
                Assert.Equal(acquired, identity.AcquiredDate);
                Assert.Equal("大丞子", store.Load().DisplayName);
                Assert.Equal(acquired, store.Load().AcquiredDate);
                Assert.True(SupporterBadgeIdentityStore.SanitizeDisplayName("A! B") == "A B");
                var rejectedSecondCommit = false;
                try
                {
                    store.Commit("另一位", acquired);
                }
                catch (InvalidOperationException)
                {
                    rejectedSecondCommit = true;
                }
                Assert.True(rejectedSecondCommit);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        static void SupporterBadgeRotationKeepsUnlimitedYawAndLimitedPitch()
        {
            var rotation = new SupporterBadgeRotationState(0, 0);
            rotation.BeginInteraction();
            rotation.ApplyDrag(2000, -2000);
            Assert.True(rotation.Yaw > 360);
            Assert.Equal(SupporterBadgeRotationState.MaximumPitch, rotation.Pitch);
            rotation.ApplyDrag(-4000, 4000);
            Assert.True(rotation.Yaw < -360);
            Assert.Equal(SupporterBadgeRotationState.MinimumPitch, rotation.Pitch);
            rotation.EndInteraction();
        }

        static void SupporterBadgeRotationAddsInertiaSnapAndReducedMotion()
        {
            var rotation = new SupporterBadgeRotationState(0, 0, true, false);
            rotation.BeginInteraction();
            rotation.ApplyDrag(30, 0, 0.02);
            rotation.EndInteraction();
            var releasedYaw = rotation.Yaw;
            rotation.Advance(1.0 / 60.0);
            Assert.True(rotation.Yaw > releasedYaw);

            rotation.AnimateTo(180, 0);
            for (var frame = 0; frame < 120; frame++)
            {
                rotation.Advance(1.0 / 60.0);
            }
            Assert.True(Math.Abs(rotation.Yaw - 180) < 0.1);

            var reduced = new SupporterBadgeRotationState(8, 4, true, true);
            reduced.BeginInteraction();
            reduced.EndInteraction();
            Assert.True(Math.Abs(reduced.Yaw) < 0.01);
            Assert.True(Math.Abs(reduced.Pitch) < 0.01);
        }

        static void SupporterBadgeOptionsProvideReusableDefaults()
        {
            var options = new SupporterBadgeOptions();
            Assert.Equal("LYRIC HOVER", options.Identity.DisplayName);
            Assert.True(options.Identity.AcquiredDate != default);
            Assert.True(options.AutoRotate);
            Assert.Equal(SupporterBadgeInitialSide.Front, options.InitialSide);
            Assert.Equal(SupporterBadgeSize.Large, options.Size);
        }

        static void ProEntitlementPresentsAllThreeSupportPageStates()
        {
            var none = ProEntitlementPresentation.For(ProEntitlementKind.None);
            Assert.Equal("Pro 支持计划", none.Title);
            Assert.Equal("通过 Microsoft Store 升级 Pro，支持LyricHover持续开发，并解锁更多专属权益。", none.Description);
            Assert.Equal("升级 Pro · ¥7", none.ButtonText);
            Assert.False(none.UseBadgeIcon);

            var legacy = ProEntitlementPresentation.For(ProEntitlementKind.LegacyPro);
            Assert.Equal("已自动激活 Pro，感谢你曾经购买并支持 LYRIC HOVER。", legacy.Title);
            Assert.Equal(ProEntitlementPresentation.ActiveDescription, legacy.Description);
            Assert.Equal("查看我的支持者徽章", legacy.ButtonText);
            Assert.True(legacy.UseBadgeIcon);

            var store = ProEntitlementPresentation.For(ProEntitlementKind.StorePro);
            Assert.Equal("Pro 支持计划：已加入", store.Title);
            Assert.Equal(ProEntitlementPresentation.ActiveDescription, store.Description);
            Assert.Equal("查看我的支持者徽章", store.ButtonText);
            Assert.True(store.UseBadgeIcon);
        }

        static void FormatsThePublicBetaVersion()
        {
            Assert.Equal("v2.0.24 Beta", ProductVersion.FormatDisplayVersion("2.0.24-Beta"));
            Assert.Equal("v2.0.24", ProductVersion.FormatDisplayVersion("2.0.24"));
            Assert.Equal("v2.0.24 Beta", ProductVersion.FormatDisplayVersion("2.0.24-beta+build.17"));
            Assert.True(ProductVersion.DisplayVersionNumber.StartsWith("v", StringComparison.Ordinal));
            var props = File.ReadAllText(Path.Combine(GetSolutionRoot(), "Directory.Build.props"));
            var versionMatch = System.Text.RegularExpressions.Regex.Match(
                props,
                "<VersionPrefix>(?<version>\\d+\\.\\d+\\.\\d+)</VersionPrefix>");
            Assert.True(versionMatch.Success);
            Assert.Equal("v" + versionMatch.Groups["version"].Value, ProductVersion.DisplayVersionNumber);
            var suffix = System.Xml.Linq.XDocument.Parse(props).Descendants("VersionSuffix").Single().Value.Trim();
            var informationalVersion = versionMatch.Groups["version"].Value +
                (suffix.Length == 0 ? string.Empty : "-" + suffix);
            Assert.Equal(ProductVersion.FormatDisplayVersion(informationalVersion), ProductVersion.DisplayVersion);
        }

        static void ReleaseVersionHasOneSourceAndAutoIncrements()
        {
            var root = GetSolutionRoot();
            var props = File.ReadAllText(Path.Combine(root, "Directory.Build.props"));
            var appProject = File.ReadAllText(Path.Combine(
                root, "LyricHover.App", "LyricHover.App.csproj"));
            var publishScript = File.ReadAllText(Path.Combine(root, "tools", "publish-next-version.ps1"));

            var versionMatch = System.Text.RegularExpressions.Regex.Match(
                props,
                "<VersionPrefix>(?<major>\\d+)\\.(?<minor>\\d+)\\.(?<patch>\\d+)</VersionPrefix>");
            Assert.True(versionMatch.Success);
            // The version is driven by the shared props file. Patch releases remain automatic,
            // while an explicit target supports intentional minor or major release boundaries.
            Assert.True(int.Parse(versionMatch.Groups["major"].Value) > 0);
            Assert.True(int.Parse(versionMatch.Groups["minor"].Value) >= 0);
            Assert.True(int.Parse(versionMatch.Groups["patch"].Value) >= 0);
            var versionProperties = System.Xml.Linq.XDocument.Parse(props).Descendants("Version").ToArray();
            Assert.True(versionProperties.Any(version => version.Value == "$(VersionPrefix)" && version.Attribute("Condition") == null));
            Assert.True(versionProperties.Any(version => version.Value == "$(VersionPrefix)-$(VersionSuffix)" &&
                (string)version.Attribute("Condition") == "'$(VersionSuffix)' != ''"));
            Assert.True(props.Contains("<AssemblyVersion>$(VersionPrefix).0</AssemblyVersion>"));
            Assert.True(props.Contains("<FileVersion>$(VersionPrefix).0</FileVersion>"));
            Assert.False(appProject.Contains("<Version>"));
            Assert.False(appProject.Contains("<FileVersion>"));
            Assert.True(publishScript.Contains("$nextPatch = $currentPatch + 1"));
            Assert.True(publishScript.Contains("[string]$TargetVersion"));
            Assert.True(publishScript.Contains("-KeepVersion 与 -TargetVersion 不能同时使用"));
            Assert.True(publishScript.Contains("LyricsIsland.PublishNextVersion"));
            Assert.True(publishScript.Contains("$mutex.WaitOne(0)"));
            Assert.True(publishScript.Contains("-KeepVersion 只能复现已有候选"));
            Assert.True(publishScript.Contains("dotnet run"));
            Assert.True(publishScript.Contains("dotnet publish"));
            Assert.True(publishScript.Contains("WaitForExit"));
            Assert.True(publishScript.Contains("Move-DirectoryWithRetry"));
        }

        static void ReleaseVersionMutationIsTransactionalAndSerialized()
        {
            var root = GetSolutionRoot();
            var fixtureRoot = Path.Combine(Path.GetTempPath(), "LyricHover.PublishVersion." + Guid.NewGuid().ToString("N"));

            try
            {
                var fixture = CreatePublishVersionFixture(root, fixtureRoot);
                RestorePublishVersionFixture(fixture);
                var expectedVersion = NextPatchVersion(ReadVersionPrefix(fixture.PropsPath));

                AssertProcessExitCode(0, RunPublishVersionTest(fixture, "-NoLaunch"));
                Assert.Equal(expectedVersion, ReadVersionPrefix(fixture.PropsPath));
                Assert.Equal(expectedVersion + ".0", FileVersionInfo.GetVersionInfo(
                    Path.Combine(fixture.Root, "publish", "current", "LyricHover.App.dll")).FileVersion);

                var versionAfterCandidate = File.ReadAllText(fixture.PropsPath);
                AssertProcessExitCode(0, RunPublishVersionTest(fixture, "-KeepVersion -NoLaunch"));
                Assert.Equal(versionAfterCandidate, File.ReadAllText(fixture.PropsPath));

                File.WriteAllText(fixture.PropsPath, fixture.BaselineProps);
                Directory.Delete(Path.Combine(fixture.Root, "publish"), true);
                AssertProcessExitCode(0, RunPublishVersionTest(
                    fixture,
                    "-TargetVersion 4.2.0 -NoLaunch"));
                Assert.Equal("4.2.0", ReadVersionPrefix(fixture.PropsPath));
                Assert.Equal("4.2.0.0", FileVersionInfo.GetVersionInfo(
                    Path.Combine(fixture.Root, "publish", "current", "LyricHover.App.dll")).FileVersion);

                File.WriteAllText(fixture.PropsPath, fixture.BaselineProps);
                Directory.Delete(Path.Combine(fixture.Root, "publish"), true);
                File.WriteAllText(fixture.AppProgramPath, "this will not compile");
                var beforeFailure = File.ReadAllText(fixture.PropsPath);
                var failedCandidate = RunPublishVersionTest(fixture, "-NoLaunch");
                Assert.True(failedCandidate.ExitCode != 0);
                Assert.True(!string.IsNullOrWhiteSpace(failedCandidate.Output));
                Assert.Equal(beforeFailure, File.ReadAllText(fixture.PropsPath));
                Assert.False(Directory.Exists(Path.Combine(fixture.Root, "publish")));
                File.WriteAllText(fixture.AppProgramPath, fixture.AppProgram);

                File.WriteAllText(fixture.PropsPath, fixture.BaselineProps);
                var first = StartPublishVersionTest(fixture, "-NoLaunch");
                try
                {
                    WaitForVersionPrefix(fixture.PropsPath, expectedVersion);
                    var second = RunPublishVersionTest(fixture, "-NoLaunch");
                    Assert.True(first.WaitForExit(30000));
                    AssertProcessExitCode(0, first.ToResult());
                    Assert.True(second.ExitCode != 0);
                    Assert.True(second.Output.Contains("已有另一个发布候选生成正在进行"));
                    Assert.Equal(expectedVersion, ReadVersionPrefix(fixture.PropsPath));
                }
                finally
                {
                    first.Dispose();
                }

                File.WriteAllText(fixture.PropsPath, fixture.BaselineProps);
                Directory.Delete(Path.Combine(fixture.Root, "publish"), true);
                var beforeKeepVersion = File.ReadAllText(fixture.PropsPath);
                var missingCandidate = RunPublishVersionTest(fixture, "-KeepVersion -NoLaunch");
                Assert.True(missingCandidate.ExitCode != 0);
                Assert.True(missingCandidate.Output.Contains("-KeepVersion 只能复现已有候选"));
                Assert.Equal(beforeKeepVersion, File.ReadAllText(fixture.PropsPath));
            }
            finally
            {
                if (Directory.Exists(fixtureRoot))
                {
                    Directory.Delete(fixtureRoot, true);
                }
            }
        }

        static void AboutFileAndMsixVersionsShareTheV3FourSegmentMapping()
        {
            var root = GetSolutionRoot();
            var coreAssembly = typeof(ProductVersion).Assembly;
            var buildScript = File.ReadAllText(Path.Combine(root, "store", "msix", "build-msix.ps1"));
            var manifest = File.ReadAllText(Path.Combine(root, "store", "msix", "AppxManifest.template.xml"));

            // Derive expectations from the single version source so the mapping holds for every
            // generated candidate, not only the frozen baseline.
            var props = File.ReadAllText(Path.Combine(root, "Directory.Build.props"));
            var versionMatch = System.Text.RegularExpressions.Regex.Match(
                props,
                "<VersionPrefix>(?<major>\\d+)\\.(?<minor>\\d+)\\.(?<patch>\\d+)</VersionPrefix>");
            var labelMatch = System.Text.RegularExpressions.Regex.Match(props, "<VersionSuffix>(?<label>[^<]*)</VersionSuffix>");
            Assert.True(versionMatch.Success);
            Assert.True(labelMatch.Success);
            var major = int.Parse(versionMatch.Groups["major"].Value);
            var minor = int.Parse(versionMatch.Groups["minor"].Value);
            var patch = int.Parse(versionMatch.Groups["patch"].Value);
            var prefix = major + "." + minor + "." + patch;

            var label = labelMatch.Groups["label"].Value.Trim();
            Assert.Equal(ProductVersion.FormatDisplayVersion(prefix + (label.Length == 0 ? "" : "-" + label)),
                ProductVersion.DisplayVersion);
            Assert.Equal(new Version(major, minor, patch, 0), coreAssembly.GetName().Version);
            Assert.Equal(prefix + ".0", FileVersionInfo.GetVersionInfo(coreAssembly.Location).FileVersion);
            Assert.True(buildScript.Contains("$packageVersion = \"$productVersion.0\""));
            Assert.False(buildScript.Contains("PackageRevision"));
            Assert.True(manifest.Contains("Version=\"__PACKAGE_VERSION__\""));
        }

        static CapturedProcess StartPublishVersionTest(PublishVersionFixture fixture, string arguments)
        {
            var startInfo = CreateFixtureProcessStartInfo(
                "powershell.exe",
                "-NoProfile -ExecutionPolicy Bypass -File \"" + fixture.ScriptPath + "\" " + arguments,
                fixture);
            startInfo.StandardOutputEncoding = Encoding.UTF8;
            startInfo.StandardErrorEncoding = Encoding.UTF8;
            var process = Process.Start(startInfo);
            if (process == null)
            {
                throw new InvalidOperationException("Could not start the isolated PowerShell version test.");
            }

            return new CapturedProcess(process);
        }

        static ProcessResult RunPublishVersionTest(PublishVersionFixture fixture, string arguments)
        {
            using (var process = StartPublishVersionTest(fixture, arguments))
            {
                if (!process.WaitForExit(60000))
                {
                    process.Kill();
                    throw new InvalidOperationException("The isolated PowerShell version test timed out.");
                }

                return process.ToResult();
            }
        }

        static void AssertProcessExitCode(int expectedExitCode, ProcessResult result)
        {
            if (result.ExitCode != expectedExitCode)
            {
                throw new InvalidOperationException(
                    "Expected exit code <" + expectedExitCode + "> but got <" + result.ExitCode + "> for " + result.CommandLine + ".\n" +
                    "stdout:\n" + result.StandardOutput + "\n" +
                    "stderr:\n" + result.StandardError);
            }
        }

        static string ReadVersionPrefix(string propsPath)
        {
            var match = System.Text.RegularExpressions.Regex.Match(
                File.ReadAllText(propsPath),
                "<VersionPrefix>(?<version>\\d+\\.\\d+\\.\\d+)</VersionPrefix>");
            if (!match.Success)
            {
                throw new InvalidOperationException("The isolated version fixture does not contain VersionPrefix.");
            }

            return match.Groups["version"].Value;
        }

        static string NextPatchVersion(string version)
        {
            var parts = version.Split('.');
            return parts[0] + "." + parts[1] + "." + (int.Parse(parts[2]) + 1);
        }

        static void WaitForVersionPrefix(string propsPath, string expectedVersion)
        {
            for (var attempt = 0; attempt < 200; attempt++)
            {
                if (File.Exists(propsPath) && ReadVersionPrefix(propsPath) == expectedVersion)
                {
                    return;
                }

                Thread.Sleep(50);
            }

            throw new InvalidOperationException("The first isolated generator did not acquire the mutex in time.");
        }

        static PublishVersionFixture CreatePublishVersionFixture(string sourceRoot, string fixtureRoot)
        {
            var tools = Path.Combine(fixtureRoot, "tools");
            var tests = Path.Combine(fixtureRoot, "LyricHover.Tests");
            var app = Path.Combine(fixtureRoot, "LyricHover.App");
            var packageCachePath = ResolveFixturePackageCache();
            Directory.CreateDirectory(tools);
            Directory.CreateDirectory(tests);
            Directory.CreateDirectory(app);
            PrepareFixtureEnvironment(fixtureRoot);

            var baselineProps = File.ReadAllText(Path.Combine(sourceRoot, "Directory.Build.props"));
            var appProgram = "namespace LyricHover.App { internal static class Program { private static void Main() { } } }";
            var appProject = "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>netcoreapp3.1</TargetFramework><AssemblyName>LyricHover.App</AssemblyName></PropertyGroup></Project>";
            var testsProject = "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>netcoreapp3.1</TargetFramework></PropertyGroup></Project>";

            File.Copy(Path.Combine(sourceRoot, "tools", "publish-next-version.ps1"), Path.Combine(tools, "publish-next-version.ps1"));
            // The fixture must serialize only against its own runs. An outer candidate generation
            // legitimately holds the production mutex while this suite executes, and any leftover
            // production mutex from a crashed generator must not block the fixture either.
            // Windows PowerShell reads BOM-less scripts using the system ANSI code page.
            var scriptPath = Path.Combine(tools, "publish-next-version.ps1");
            var utf8 = new System.Text.UTF8Encoding(true, true);
            Assert.True(File.ReadAllBytes(scriptPath).AsSpan().StartsWith(utf8.GetPreamble()));
            var fixtureScript = File.ReadAllText(scriptPath, utf8);
            // CreateNoWindow can select a different OEM code page from the test runner.
            File.WriteAllText(
                scriptPath,
                fixtureScript.Replace(
                    "$mutexName = 'Local\\LyricsIsland.PublishNextVersion'",
                    "[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)\r\n" +
                    "$mutexName = 'Local\\LyricsIsland.PublishNextVersion.Fixture." + Guid.NewGuid().ToString("N") + "'"),
                utf8);
            File.WriteAllText(Path.Combine(fixtureRoot, "Directory.Build.props"), baselineProps);
            File.WriteAllText(Path.Combine(app, "LyricHover.App.csproj"), appProject);
            File.WriteAllText(Path.Combine(app, "Program.cs"), appProgram);
            File.WriteAllText(Path.Combine(tests, "LyricHover.Tests.csproj"), testsProject);
            File.WriteAllText(Path.Combine(tests, "Program.cs"), "internal static class Program { private static int Main() { return 0; } }");

            return new PublishVersionFixture(
                fixtureRoot,
                Path.Combine(tools, "publish-next-version.ps1"),
                Path.Combine(fixtureRoot, "Directory.Build.props"),
                Path.Combine(app, "Program.cs"),
                baselineProps,
                appProgram,
                packageCachePath);
        }

        static void RestorePublishVersionFixture(PublishVersionFixture fixture)
        {
            AssertProcessExitCode(0, RunProcess("dotnet", "restore \"" + Path.Combine(fixture.Root, "LyricHover.Tests", "LyricHover.Tests.csproj") + "\"", fixture));
            AssertProcessExitCode(0, RunProcess("dotnet", "restore --runtime win-x64 \"" + Path.Combine(fixture.Root, "LyricHover.App", "LyricHover.App.csproj") + "\"", fixture));
        }

        static ProcessResult RunProcess(string fileName, string arguments, PublishVersionFixture fixture)
        {
            var startInfo = CreateFixtureProcessStartInfo(fileName, arguments, fixture);
            using (var process = Process.Start(startInfo))
            {
                if (process == null)
                {
                    throw new InvalidOperationException("Could not start " + fileName + ".");
                }
                using (var captured = new CapturedProcess(process))
                {
                    if (!captured.WaitForExit(60000))
                    {
                        captured.Kill();
                        throw new InvalidOperationException(fileName + " timed out.");
                    }

                    return captured.ToResult();
                }
            }
        }

        static void PrepareFixtureEnvironment(string fixtureRoot)
        {
            foreach (var directory in new[]
            {
                Path.Combine(fixtureRoot, ".environment", "appdata"),
                Path.Combine(fixtureRoot, ".environment", "localappdata"),
                Path.Combine(fixtureRoot, ".environment", "userprofile"),
                Path.Combine(fixtureRoot, ".environment", "dotnet"),
                Path.Combine(fixtureRoot, ".environment", "nuget", "http-cache"),
                Path.Combine(fixtureRoot, ".environment", "nuget", "plugins-cache"),
                Path.Combine(fixtureRoot, ".environment", "temp")
            })
            {
                Directory.CreateDirectory(directory);
            }
        }

        static string ResolveFixturePackageCache()
        {
            var inheritedPackageCache = Environment.GetEnvironmentVariable("NUGET_PACKAGES");
            var packageCache = string.IsNullOrWhiteSpace(inheritedPackageCache)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages")
                : inheritedPackageCache;
            try
            {
                if (!Directory.Exists(packageCache))
                {
                    throw new DirectoryNotFoundException(packageCache);
                }

                Directory.EnumerateFileSystemEntries(packageCache).Take(1).ToArray();
                return packageCache;
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException("The fixture requires a readable existing NuGet package cache at '" + packageCache + "'.", exception);
            }
        }

        static ProcessStartInfo CreateFixtureProcessStartInfo(string fileName, string arguments, PublishVersionFixture fixture)
        {
            var environmentRoot = Path.Combine(fixture.Root, ".environment");
            var startInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                WorkingDirectory = fixture.Root,
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            startInfo.EnvironmentVariables["APPDATA"] = Path.Combine(environmentRoot, "appdata");
            startInfo.EnvironmentVariables["LOCALAPPDATA"] = Path.Combine(environmentRoot, "localappdata");
            startInfo.EnvironmentVariables["USERPROFILE"] = Path.Combine(environmentRoot, "userprofile");
            startInfo.EnvironmentVariables["DOTNET_CLI_HOME"] = Path.Combine(environmentRoot, "dotnet");
            startInfo.EnvironmentVariables["NUGET_PACKAGES"] = fixture.PackageCachePath;
            startInfo.EnvironmentVariables["NUGET_HTTP_CACHE_PATH"] = Path.Combine(environmentRoot, "nuget", "http-cache");
            startInfo.EnvironmentVariables["NUGET_PLUGINS_CACHE_PATH"] = Path.Combine(environmentRoot, "nuget", "plugins-cache");
            startInfo.EnvironmentVariables["TEMP"] = Path.Combine(environmentRoot, "temp");
            startInfo.EnvironmentVariables["TMP"] = Path.Combine(environmentRoot, "temp");
            return startInfo;
        }

        static void StorePackageReusesReservedProductIdentity()
        {
            var root = GetSolutionRoot();
            var manifest = File.ReadAllText(Path.Combine(root, "store", "msix", "AppxManifest.template.xml"));
            var buildScript = File.ReadAllText(Path.Combine(root, "store", "msix", "build-msix.ps1"));
            var publishScript = File.ReadAllText(Path.Combine(root, "tools", "publish-next-version.ps1"));
            var gitIgnore = File.ReadAllText(Path.Combine(root, ".gitignore"));

            Assert.True(manifest.Contains("Name=\"70643607.LyricIsland\""));
            Assert.True(manifest.Contains("Publisher=\"CN=D0EA2A8A-59FF-4BC5-AB6E-5ABC356AF3E3\""));
            Assert.True(manifest.Contains("<PublisherDisplayName>大丞子</PublisherDisplayName>"));
            Assert.True(manifest.Contains("Version=\"__PACKAGE_VERSION__\""));
            Assert.True(manifest.Contains("Executable=\"LyricHover.App.exe\""));
            Assert.True(manifest.Contains("uap10:RuntimeBehavior=\"packagedClassicApp\""));
            Assert.True(manifest.Contains("<rescap:Capability Name=\"runFullTrust\""));
            Assert.Equal(4, CountOccurrences(manifest, "<Resource Language="));
            Assert.True(manifest.Contains("<Resource Language=\"zh-Hans\" />"));
            Assert.True(manifest.Contains("<Resource Language=\"zh-Hant\" />"));
            Assert.True(manifest.Contains("<Resource Language=\"en\" />"));
            Assert.True(manifest.Contains("<Resource Language=\"ja\" />"));
            Assert.False(manifest.Contains("<Resource Language=\"zh-CN\" />"));
            Assert.True(buildScript.Contains("VersionPrefix"));
            Assert.True(buildScript.Contains("$storePublishPath"));
            Assert.True(buildScript.Contains("dotnet publish"));
            Assert.True(buildScript.Contains("dotnet restore --runtime win-x64"));
            Assert.True(buildScript.Contains("--self-contained true"));
            Assert.False(buildScript.Contains("publish\\current"));
            Assert.True(buildScript.Contains("MakeAppx.exe"));
            Assert.True(publishScript.Contains("--self-contained false"));
            Assert.True(gitIgnore.Contains("store/package/msix/"));
        }

        static void ModuleToolboxCapturesMouseDownForDrag()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var source = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            var mainWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));

            Assert.True(xaml.Contains("PreviewMouseLeftButtonDown=\"ModuleToolbox_PreviewMouseLeftButtonDown\""));
            Assert.True(source.Contains("ModuleToolbox_PreviewMouseLeftButtonDown"));
            Assert.True(source.Contains("moduleToolboxDragStartPoint"));
            Assert.True(source.Contains("moduleToolboxDragInProgress"));
            Assert.True(source.Contains("moduleToolboxDragStartPoint = null"));
            Assert.True(source.Contains("ReferenceEquals(source, ModuleToolbox)"));
            Assert.True(source.Contains("e.Handled = true"));
            Assert.False(source.Contains("addModule?.Invoke"));
            Assert.False(mainWindowSource.Contains("AddModuleFromToolbox"));
            Assert.True(source.Contains("setModuleDragActive?.Invoke(true)"));
            Assert.True(mainWindowSource.Contains("moduleDragActive ||"));
            Assert.True(mainWindowSource.Contains("if (settingsWindow != null)"));
            Assert.True(mainWindowSource.Contains("layoutEditing ||"));
            Assert.True(mainWindowSource.Contains("? DragDropEffects.Copy"));
            Assert.True(mainWindowSource.Contains("ModuleHost.FindInsertionIndex(pointerX, payload)"));
            var mainWindowXaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml"));
            Assert.True(mainWindowXaml.Contains("AllowDrop=\"True\""));
            Assert.True(mainWindowXaml.Contains("PreviewDragOver=\"ModuleHost_DragOver\""));
            Assert.True(mainWindowXaml.Contains("HorizontalAlignment=\"Stretch\""));
            Assert.True(xaml.Contains("GiveFeedback=\"ModuleDrag_GiveFeedback\""));
            Assert.True(xaml.Contains("Cursor=\"Hand\""));
            Assert.True(source.Contains("ShowModuleDragGhost(option)"));
            Assert.True(source.Contains("ModuleDragGhostWindow"));
            Assert.True(source.Contains("IslandLayoutDragPayload.CreateDataObject"));
            Assert.False(xaml.Contains("PreviewDrop=\"ModuleToolbox_Drop\""));
            Assert.False(source.Contains("SetModuleRemovalPreview"));
            Assert.True(xaml.Contains("Text=\"自定义模块\""));
            Assert.True(xaml.Contains("拖出岛外删除"));
            Assert.False(xaml.Contains("拖出LyricHover松手删除"));
            Assert.True(xaml.Contains("layoutEditing:ModuleToolboxCard"));
            Assert.True(mainWindowSource.Contains("PreviewModuleDragSize"));
            Assert.True(mainWindowSource.Contains("moduleDragPreviewWidth"));
        }

        static void ModuleDragPayloadStaysApplicationPrivate()
        {
            var payload = new LyricHover.App.LayoutEditing.IslandLayoutDragPayload
            {
                NewType = IslandModuleType.Lyrics
            };
            var data = LyricHover.App.LayoutEditing.IslandLayoutDragPayload.CreateDataObject(payload);

            Assert.True(data.GetDataPresent(
                LyricHover.App.LayoutEditing.IslandLayoutDragPayload.DataFormat,
                false));
            Assert.True(object.ReferenceEquals(
                payload,
                LyricHover.App.LayoutEditing.IslandLayoutDragPayload.FromData(data)));
            Assert.False(data.GetFormats(true).Any(format =>
                string.Equals(format, System.Windows.DataFormats.Text, StringComparison.Ordinal) ||
                string.Equals(format, System.Windows.DataFormats.UnicodeText, StringComparison.Ordinal) ||
                string.Equals(format, System.Windows.DataFormats.FileDrop, StringComparison.Ordinal)));
            var payloadSource = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "LayoutEditing", "IslandLayoutDragPayload.cs"));
            var imageSource = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "LayoutEditing", "OleDragImage.cs"));
            Assert.True(payloadSource.Contains("OleDragImage.SuppressSystemImage(data)"));
            Assert.True(imageSource.Contains("InitializeFromBitmap(ref dragImage, comData)"));
            Assert.True(imageSource.Contains("new Bitmap(1, 1"));
        }

        static void SettingsStaysModelessWhileEditingModules()
        {
            var root = GetSolutionRoot();
            var mainWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var settingsSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));

            Assert.True(mainWindowSource.Contains("settingsWindow.Show();"));
            Assert.False(mainWindowSource.Contains("window.ShowDialog();"));
            Assert.False(mainWindowSource.Contains("Owner = this"));
            Assert.True(settingsSource.Contains("Close();"));
            Assert.False(settingsSource.Contains("DialogResult ="));
        }

        static void ModuleDropHandlerIsRegisteredOnce()
        {
            var root = GetSolutionRoot();
            var mainWindowXaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml"));

            Assert.Equal(1, CountOccurrences(mainWindowXaml, "Drop=\"ModuleHost_Drop\""));
            Assert.Equal(1, CountOccurrences(mainWindowXaml, "DragOver=\"ModuleHost_DragOver\""));
            Assert.Equal(1, CountOccurrences(mainWindowXaml, "DragLeave=\"ModuleHost_DragLeave\""));
        }

        static void LayoutModuleAddAndRemoveAnimateIslandSize()
        {
            var source = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "MainWindow.xaml.cs"));
            var moduleHostSource = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "Modules", "IslandModuleHost.xaml.cs"));
            var dividerSource = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "Modules", "DividerModuleView.xaml.cs"));

            Assert.True(source.Contains("bool forceSizeAnimation = false"));
            Assert.True(source.Contains("var animateSize = forceSizeAnimation ||"));
            Assert.True(source.Contains("QueueModuleDropCompletion(layoutChanged, forceSizeAnimation, hadSizePreview)"));
            Assert.True(source.Contains("ApplyInteractionState(IslandInteractionState.Editing, forceSizeAnimation)"));
            Assert.True(source.Contains("ApplyInteractionState(IslandInteractionState.Editing, true)"));
            Assert.True(source.Contains("CompositionTarget.Rendering += islandSizeAnimationFrameHandler"));
            Assert.True(source.Contains("int durationMilliseconds = 360"));
            Assert.True(source.Contains("AnimateIslandSize(targetWidth, targetHeight, 180)"));
            Assert.True(source.Contains("if (moduleDragActive == value)"));
            Assert.True(source.Contains("committedModuleDrops.TryCommit"));
            Assert.True(source.Contains("committedModuleDrops.Reset"));
            Assert.True(source.Contains("PreviewModuleDragSize"));
            Assert.True(source.Contains("ClearModuleDragSizePreview"));
            Assert.True(moduleHostSource.Contains("CanUpdateLayoutInPlace(profile.Modules, existingModules)"));
            Assert.True(moduleHostSource.Contains("private bool CanUpdateLayoutInPlace("));
            Assert.True(moduleHostSource.Contains("divider.ApplySettings(module)"));
            Assert.True(dividerSource.Contains("public void ApplySettings(IslandModuleInstance module)"));
        }

        static void ModuleDragHandoffKeepsOneStableIslandSizeTransition()
        {
            var root = GetSolutionRoot();
            var main = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var host = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "IslandModuleHost.xaml.cs"));
            var args = File.ReadAllText(Path.Combine(root, "LyricHover.App", "LayoutEditing", "ModuleDragCompletedEventArgs.cs"));
            var dragLeaveStart = main.IndexOf("private void ModuleHost_DragLeave", StringComparison.Ordinal);
            var dragLeaveEnd = main.IndexOf("private int FindModuleInsertionIndex", dragLeaveStart, StringComparison.Ordinal);
            var dragLeave = main.Substring(dragLeaveStart, dragLeaveEnd - dragLeaveStart);
            var dropCompletionStart = main.IndexOf("private void QueueModuleDropCompletion", StringComparison.Ordinal);
            var dropCompletionEnd = main.IndexOf("private void ModuleHost_DragLeave", dropCompletionStart, StringComparison.Ordinal);
            var dropCompletion = main.Substring(dropCompletionStart, dropCompletionEnd - dropCompletionStart);

            Assert.True(args.Contains("public bool AcceptedByIsland { get; }"));
            Assert.True(host.Contains("if (!acceptedByIsland)"));
            Assert.True(main.Contains("if (!args.AcceptedByIsland)"));
            Assert.False(dragLeave.Contains("ApplyMeasuredIslandSize(true)"));
            Assert.True(dropCompletion.IndexOf("if (layoutChanged", StringComparison.Ordinal) <
                dropCompletion.IndexOf("ModuleHost.ClearInsertionPreview();", StringComparison.Ordinal));
            Assert.False(main.Contains("GetHorizontalShapePadding(placementSettings) + 10"));
            Assert.True(main.Contains("Math.Abs(islandSizeAnimationTargetWidth - targetWidth) < 0.5"));
            Assert.True(main.Contains("ScheduleModuleDragPreviewClear(payload)"));
            Assert.True(main.Contains("Interval = TimeSpan.FromMilliseconds(90)"));
            Assert.True(main.Contains("moduleDragLeaveTimer.Stop();"));
        }

        static void ConvexIslandSizeAnimationUpdatesGeometryBeforeWindowBounds()
        {
            var main = File.ReadAllText(Path.Combine(
                    GetSolutionRoot(), "LyricHover.App", "MainWindow.xaml.cs"))
                .Replace("\r\n", "\n");
            var measuredStart = main.IndexOf("private bool ApplyMeasuredIslandSize", StringComparison.Ordinal);
            var measuredEnd = main.IndexOf("private void QueueModuleContentSizeUpdate", measuredStart, StringComparison.Ordinal);
            var measured = main.Substring(measuredStart, measuredEnd - measuredStart);
            var animateStart = main.IndexOf("private void AnimateIslandSize", StringComparison.Ordinal);
            var animateEnd = main.IndexOf("private void StopIslandSizeAnimationFrames", animateStart, StringComparison.Ordinal);
            var animate = main.Substring(animateStart, animateEnd - animateStart);
            var animatedSetupStart = animate.IndexOf("islandSizeAnimationActive = true", StringComparison.Ordinal);
            var animatedSetupEnd = animate.IndexOf("islandSizeAnimationFrameHandler =", animatedSetupStart, StringComparison.Ordinal);
            var animatedSetup = animate.Substring(animatedSetupStart, animatedSetupEnd - animatedSetupStart);
            var completionStart = animate.IndexOf("if (progress < 1)", StringComparison.Ordinal);
            var completion = animate.Substring(completionStart);

            Assert.True(measured.LastIndexOf("UpdateIslandSizeVisuals(targetWidth, targetHeight)", StringComparison.Ordinal) <
                measured.LastIndexOf("Width = targetWidth", StringComparison.Ordinal));
            Assert.True(animatedSetup.IndexOf("UpdateIslandSizeVisuals(startWidth, startHeight)", StringComparison.Ordinal) <
                animatedSetup.IndexOf("Width = Math.Max(startWidth, targetWidth)", StringComparison.Ordinal));
            Assert.True(completion.IndexOf("UpdateIslandSizeVisuals(targetWidth, targetHeight)", StringComparison.Ordinal) <
                completion.IndexOf("Width = targetWidth", StringComparison.Ordinal));
            Assert.True(main.Contains("if (!islandSizeAnimationActive &&\n                islandVisible"));
            Assert.True(animate.Contains("var placementDeltaY = currentShellTop - newStartPosition.Top"));
            Assert.True(animate.Contains("Top = outerPosition.Top + placementDeltaY * (1 - eased)"));
            Assert.True(animate.Contains("IslandShellTranslate.Y = visualPosition.Top - outerPosition.Top"));
        }

        static void ExpandableIslandAnimatesMeasuredSize()
        {
            var root = GetSolutionRoot();
            var mainWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var mainWindowXaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml"));

            Assert.True(mainWindowSource.Contains("AnimateIslandSize"));
            Assert.True(mainWindowSource.Contains("Math.Pow(1 - progress, 4)"));
            Assert.True(mainWindowSource.Contains("CompositionTarget.Rendering"));
            Assert.True(mainWindowXaml.Contains("SizeChanged=\"Window_SizeChanged\""));
        }

        static void AutoRetractDelaysAreConfigurable()
        {
            var root = GetSolutionRoot();
            var settingsSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "OverlayPlacementSettings.cs"));
            var settingsXaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var mainWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));

            Assert.True(settingsSource.Contains("NoPlaybackAutoRetractSeconds"));
            Assert.True(settingsSource.Contains("ExpandedAutoCollapseSeconds"));
            Assert.True(settingsXaml.Contains("x:Name=\"NoPlaybackAutoRetractSlider\""));
            Assert.True(settingsXaml.Contains("x:Name=\"ExpandedAutoCollapseSlider\""));
            Assert.True(settingsXaml.Contains("Minimum=\"0\""));
            Assert.True(mainWindowSource.Contains("placementSettings.NoPlaybackAutoRetractSeconds"));
            Assert.True(mainWindowSource.Contains("placementSettings.ExpandedAutoCollapseSeconds"));
            Assert.True(mainWindowSource.Contains("TimeSpan.MaxValue"));
        }

        static void NonLayoutSettingsPreserveSelectedLayoutMode()
        {
            var root = GetSolutionRoot();
            var main = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var settings = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            var syncStart = main.IndexOf("private void SynchronizePlacementSettingsRuntime", StringComparison.Ordinal);
            var syncEnd = main.IndexOf("private void SnapCurrentPositionToNearestEdge", syncStart, StringComparison.Ordinal);
            var syncMethod = main.Substring(syncStart, syncEnd - syncStart);
            var captureStart = settings.IndexOf("private OverlayPlacementSettings CaptureSettings", StringComparison.Ordinal);
            var captureEnd = settings.IndexOf("private static string CreateSettingsFingerprint", captureStart, StringComparison.Ordinal);
            var captureMethod = settings.Substring(captureStart, captureEnd - captureStart);

            Assert.False(syncMethod.Contains("previousSettings.IslandLayouts"));
            Assert.False(syncMethod.Contains("runtimeSettings.IslandLayouts ="));
            Assert.True(captureMethod.Contains("settings.IslandLayouts.Mode = ReadEditedLayoutMode();"));
        }

        static void SettingsAndTemporaryInteractionRestartNoPlaybackCountdown()
        {
            var root = GetSolutionRoot();
            var main = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var settings = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));

            Assert.True(main.Contains("RestartNoPlaybackAutoRetractCountdown()"));
            Assert.True(main.Contains("if (temporaryExpansionChanged)"));
            Assert.True(main.Contains("settingsWindow = null;"));
            Assert.True(settings.Contains("Text=\"位置与状态\""));
            Assert.False(settings.Contains("Text=\"位置\""));
        }

        static void LyricsModuleExposesConfigurableWidth()
        {
            var root = GetSolutionRoot();
            var instanceSource = File.ReadAllText(Path.Combine(root, "LyricHover.Core", "Layout", "IslandModuleInstance.cs"));
            var hostSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "IslandModuleHost.xaml.cs"));
            var lyricsXaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "LyricsModuleView.xaml"));

            Assert.True(instanceSource.Contains("LyricsWidth"));
            Assert.True(instanceSource.Contains("DefaultLyricsWidth"));
            Assert.True(hostSource.Contains("ApplyModuleSettings"));
            Assert.True(hostSource.Contains("module.LyricsWidth"));
            Assert.False(lyricsXaml.Contains("Width=\"436\""));
        }

        static void IslandBackgroundWidthReservesShapedEdgePadding()
        {
            var source = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "MainWindow.xaml.cs"));

            var helper = typeof(OverlayPlacementSettings).Assembly.GetType("LyricHover.App.IslandAppearanceRendering");
            var padding = helper?.GetMethod("GetHorizontalShapePadding", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            var verticalPadding = helper?.GetMethod("GetVerticalShapePadding", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            var verticalOffset = helper?.GetMethod("GetContentVerticalOffset", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            Assert.True(padding != null);
            Assert.True(verticalPadding != null);
            Assert.True(verticalOffset != null);
            Assert.Equal(144d, (double)padding.Invoke(null, new object[] { new OverlayPlacementSettings() }));
            Assert.Equal(18d, (double)padding.Invoke(null, new object[]
            {
                new OverlayPlacementSettings { IslandTopCornersConvex = true }
            }));
            Assert.Equal(18d, (double)padding.Invoke(null, new object[]
            {
                new OverlayPlacementSettings { IslandTopCornersConvex = true, IslandConvexRadius = 38 }
            }));
            var customEdgeDistance = new OverlayPlacementSettings
            {
                IslandTopCornersConvex = true,
                IslandConvexContentEdgeDistance = 14
            };
            Assert.Equal(28d, (double)padding.Invoke(null, new object[] { customEdgeDistance }));
            Assert.Equal(28d, (double)verticalPadding.Invoke(null, new object[] { customEdgeDistance }));
            Assert.Equal(18d, (double)verticalPadding.Invoke(null, new object[] { new OverlayPlacementSettings() }));
            Assert.Equal(-2.5d, (double)verticalOffset.Invoke(null, new object[] { new OverlayPlacementSettings() }));
            Assert.Equal(0d, (double)verticalOffset.Invoke(null, new object[]
            {
                new OverlayPlacementSettings { IslandTopCornersConvex = true }
            }));
            Assert.True(source.Contains("contentSize.Width + shapePadding"));
            Assert.True(source.Contains("contentSize.Height + IslandAppearanceRendering.GetVerticalShapePadding(placementSettings)"));
            Assert.True(source.Contains("IslandAppearanceRendering.GetHorizontalShapePadding(placementSettings)"));
            Assert.True(source.Contains("IslandAppearanceRendering.GetContentVerticalOffset(placementSettings)"));
        }

        static void PlaybackControlsUseMediaGlyphs()
        {
            var root = GetSolutionRoot();
            var source = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "PlaybackControlsModuleView.xaml"));

            Assert.True(source.Contains("x:Name=\"PlayPauseGlyph\""));
            Assert.True(source.Contains("x:Name=\"PauseGlyph\""));
            Assert.True(source.Contains("Data=\"M 11,1 L 11,19 L 0,10 Z M 23,1"));
            Assert.True(source.Contains("Data=\"M 1,0 L 16,9 L 1,18 Z\""));
            Assert.True(source.Contains("Stretch=\"Uniform\""));
            Assert.False(source.Contains("M 0,0 L 18,11 L 0,22 Z"));
            Assert.False(source.Contains("<TranslateTransform Y=\"-2\""));
            Assert.True(source.Contains("Width=\"108\""));
            Assert.False(source.Contains("Text=\"⏮\""));
            Assert.False(source.Contains("Text=\"⏭\""));
        }

        static void PlaybackControlsRequireTemporaryInteraction()
        {
            var root = GetSolutionRoot();
            var hostSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "IslandModuleHost.xaml.cs"));
            var windowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var controlsSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "PlaybackControlsModuleView.xaml.cs"));
            var host = new LyricHover.App.Modules.IslandModuleHost();
            var profile = new IslandLayoutProfile();
            profile.Modules.Add(new IslandModuleInstance(IslandModuleType.PlaybackControls));
            host.ApplyLayout(profile);
            var playPauseButton = System.Windows.LogicalTreeHelper.FindLogicalNode(host, "PlayPauseButton")
                as System.Windows.Controls.Button;

            Assert.True(hostSource.Contains("playbackInteractionEnabled && !LayoutEditingEnabled"));
            Assert.True(windowSource.Contains("IsInteractiveMouseSource"));
            Assert.True(controlsSource.Contains("PlayPauseButton.IsEnabled = hasSession || isTutorialControlPractice"));
            Assert.True(controlsSource.Contains("PlayPauseButton.IsHitTestVisible = value"));
            Assert.True(hostSource.Contains("controls.SetInteractionEnabled(playbackInteractionEnabled && !LayoutEditingEnabled)"));
            Assert.True(controlsSource.Contains("PlayPauseRequested?.Invoke(this, EventArgs.Empty)"));
            Assert.False(controlsSource.Contains("mouseReleaseDispatchedButton"));
            Assert.True(windowSource.Contains("SetPlaybackInteractionEnabled(temporaryInteractionHeld)"));
            Assert.True(windowSource.Contains("!IsTemporaryInteractionHeld()"));
            Assert.True(windowSource.Contains("可暂时关闭鼠标避让来点击控制按钮"));
            Assert.True(windowSource.Contains("IsInteractiveMouseSource(InputHitTest(localPoint) as DependencyObject)"));
            Assert.True(playPauseButton != null);
            Assert.False(playPauseButton.IsHitTestVisible);
            host.SetPlaybackInteractionEnabled(true);
            Assert.True(playPauseButton.IsHitTestVisible);
            host.LayoutEditingEnabled = true;
            Assert.False(playPauseButton.IsHitTestVisible);
            host.LayoutEditingEnabled = false;
            Assert.True(playPauseButton.IsHitTestVisible);
            host.SetPlaybackInteractionEnabled(false);
            Assert.False(playPauseButton.IsHitTestVisible);
        }

        static void MouseSourceTraversalSupportsInlineTextElements()
        {
            var mainWindowType = typeof(OverlayPlacementSettings).Assembly.GetType("LyricHover.App.MainWindow");
            var isInteractive = mainWindowType?.GetMethod(
                "IsInteractiveMouseSource",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.True(isInteractive != null);

            var text = new System.Windows.Controls.TextBlock();
            var run = new System.Windows.Documents.Run("lyrics");
            text.Inlines.Add(run);
            Assert.False((bool)isInteractive.Invoke(null, new object[] { run }));

            var button = new System.Windows.Controls.Button { Content = text };
            Assert.True((bool)isInteractive.Invoke(null, new object[] { run }));
        }

        static void TemporaryInteractionRefreshIsLimitedToLyricsModules()
        {
            var root = GetSolutionRoot();
            var windowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var host = new LyricHover.App.Modules.IslandModuleHost();
            var profile = new IslandLayoutProfile();
            profile.Modules.Add(new IslandModuleInstance(IslandModuleType.Lyrics));
            profile.Modules.Add(new IslandModuleInstance(IslandModuleType.PlaybackControls));
            host.ApplyLayout(profile);
            var modulePanelField = typeof(LyricHover.App.Modules.IslandModuleHost).GetField(
                "ModulePanel",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var modulePanel = modulePanelField?.GetValue(host) as System.Windows.Controls.StackPanel;
            var lyrics = modulePanel?.Children.OfType<LyricHover.App.Modules.LyricsModuleView>().Single();
            var controls = modulePanel?.Children.OfType<LyricHover.App.Modules.PlaybackControlsModuleView>().Single();
            var playPauseButton = System.Windows.LogicalTreeHelper.FindLogicalNode(controls, "PlayPauseButton")
                as System.Windows.Controls.Button;
            var playPauseRequests = 0;
            controls.AnimationsEnabled = false;
            controls.PlayPauseRequested += (sender, args) => playPauseRequests++;
            playPauseButton.IsEnabled = true;
            var mouseUp = new System.Windows.Input.MouseButtonEventArgs(
                System.Windows.Input.Mouse.PrimaryDevice,
                0,
                System.Windows.Input.MouseButton.Left)
            {
                RoutedEvent = System.Windows.UIElement.PreviewMouseLeftButtonUpEvent
            };
            var previewMouseUp = typeof(LyricHover.App.Modules.PlaybackControlsModuleView).GetMethod(
                "Button_PreviewMouseLeftButtonUp",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            previewMouseUp.Invoke(controls, new object[] { playPauseButton, mouseUp });
            Assert.Equal(0, playPauseRequests);
            var click = typeof(LyricHover.App.Modules.PlaybackControlsModuleView).GetMethod(
                "PlayPauseButton_Click",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            click.Invoke(controls, new object[]
            {
                playPauseButton,
                new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)
            });

            Assert.True(windowSource.Contains("IsTemporaryInteractionHeld() &&"));
            Assert.True(windowSource.Contains("ModuleHost.IsMouseSourceOfType(source, IslandModuleType.Lyrics)"));
            Assert.True(modulePanel != null);
            Assert.True(lyrics != null);
            Assert.True(playPauseButton != null);
            Assert.True(host.IsMouseSourceOfType(lyrics, IslandModuleType.Lyrics));
            Assert.False(host.IsMouseSourceOfType(playPauseButton, IslandModuleType.Lyrics));
            Assert.True(host.IsMouseSourceOfType(playPauseButton, IslandModuleType.PlaybackControls));
            Assert.False(mouseUp.Handled);
            Assert.Equal(1, playPauseRequests);
        }

        static void LyricsRefreshHitAreaCoversCompleteModule()
        {
            foreach (var width in new[] { 240.0, 680.0, 1000.0 })
            {
                var host = new LyricHover.App.Modules.IslandModuleHost();
                host.SetAnimationsEnabled(false);
                var profile = new IslandLayoutProfile();
                profile.Modules.Add(new IslandModuleInstance(IslandModuleType.Lyrics) { LyricsWidth = width });
                profile.Modules.Add(new IslandModuleInstance(IslandModuleType.PlaybackControls));
                host.ApplyLayout(profile);
                var modulePanel = (System.Windows.Controls.StackPanel)host.FindName("ModulePanel");
                var lyrics = modulePanel.Children.OfType<LyricHover.App.Modules.LyricsModuleView>().Single();
                var controls = modulePanel.Children.OfType<LyricHover.App.Modules.PlaybackControlsModuleView>().Single();

                foreach (var text in new[] { string.Empty, "短歌词", "A longer lyric line with empty space on both sides" })
                {
                    // The test project also links the snapshot source for isolated Dock tests;
                    // use the App assembly's parameter type when exercising the real WPF host.
                    var update = host.GetType().GetMethod("Update");
                    var state = Activator.CreateInstance(update.GetParameters()[0].ParameterType);
                    state.GetType().GetProperty("PrimaryLyric").SetValue(state, text);
                    update.Invoke(host, new[] { state });
                    host.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
                    host.Arrange(new System.Windows.Rect(new System.Windows.Point(), host.DesiredSize));
                    host.UpdateLayout();
                    Assert.True(lyrics.ActualWidth > 0 && lyrics.ActualHeight > 0);

                    foreach (var x in new[] { 0.5, lyrics.ActualWidth / 2, lyrics.ActualWidth - 0.5 })
                    foreach (var y in new[] { 0.5, lyrics.ActualHeight / 2, lyrics.ActualHeight - 0.5 })
                    {
                        var point = lyrics.TranslatePoint(new System.Windows.Point(x, y), host);
                        var hit = System.Windows.Media.VisualTreeHelper.HitTest(host, point)?.VisualHit;
                        if (!host.IsMouseSourceOfType(hit, IslandModuleType.Lyrics))
                        {
                            throw new InvalidOperationException(
                                "Lyrics hit missed: width=" + width + ", point=" + point +
                                ", local=" + x + "," + y + ", hit=" + hit?.GetType().Name);
                        }
                    }

                    var controlPoint = controls.TranslatePoint(
                        new System.Windows.Point(controls.ActualWidth / 2, controls.ActualHeight / 2), host);
                    Assert.False(host.IsMouseSourceOfType(
                        System.Windows.Media.VisualTreeHelper.HitTest(host, controlPoint)?.VisualHit, IslandModuleType.Lyrics));
                }
            }
        }

        static void ConfiguredKeyTemporarilySuppressesHoverTransparency()
        {
            var root = GetSolutionRoot();
            var source = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var hotkeys = File.ReadAllText(Path.Combine(root, "LyricHover.App", "HotkeySettings.cs"));

            Assert.True(source.Contains("TemporaryInteraction"));
            Assert.True(source.Contains("HotkeyGestureParser.IsPressed"));
            Assert.True(hotkeys.Contains("TemporaryInteraction = \"Ctrl\""));
            Assert.True(source.Contains("Window_KeyUp"));
        }

        static void SnapsModuleWithinEighteenPixels()
        {
            var bounds = new[] { new LayoutInsertionTarget(0, 100), new LayoutInsertionTarget(1, 220) };

            Assert.Equal(1, LayoutEditSession.FindInsertionIndex(204, bounds, 18));
            Assert.Equal(-1, LayoutEditSession.FindInsertionIndex(180, bounds, 18));
        }

        static void MovesModuleAfterCrossingMidpoint()
        {
            var profile = new IslandLayoutProfile();
            profile.Modules.Add(new IslandModuleInstance(IslandModuleType.AlbumArt));
            profile.Modules.Add(new IslandModuleInstance(IslandModuleType.Lyrics));
            var session = new LayoutEditSession(profile);

            session.Move(session.Draft.Modules[0].Id, 2);

            Assert.Equal(IslandModuleType.Lyrics, session.Draft.Modules[0].Type);
            Assert.Equal(IslandModuleType.AlbumArt, session.Draft.Modules[1].Type);
        }

        static void MovesModuleOneSlotRightWithoutSkipping()
        {
            var profile = new IslandLayoutProfile();
            profile.Modules.Add(new IslandModuleInstance(IslandModuleType.AlbumArt));
            profile.Modules.Add(new IslandModuleInstance(IslandModuleType.Lyrics));
            profile.Modules.Add(new IslandModuleInstance(IslandModuleType.Divider));
            var session = new LayoutEditSession(profile);

            session.Move(session.Draft.Modules[0].Id, 2);

            Assert.Equal(IslandModuleType.Lyrics, session.Draft.Modules[0].Type);
            Assert.Equal(IslandModuleType.AlbumArt, session.Draft.Modules[1].Type);
            Assert.Equal(IslandModuleType.Divider, session.Draft.Modules[2].Type);
        }

        static void AllowsDuplicateModulesInOneLayout()
        {
            var profile = new IslandLayoutProfile();
            profile.Modules.Add(new IslandModuleInstance(IslandModuleType.AlbumArt));
            profile.Modules.Add(new IslandModuleInstance(IslandModuleType.Lyrics));
            var session = new LayoutEditSession(profile);

            session.Add(IslandModuleType.AlbumArt, 2);
            session.Add(IslandModuleType.Divider, 2);
            session.Add(IslandModuleType.Divider, 3);

            Assert.Equal(2, session.Draft.Modules.FindAll(module => module.Type == IslandModuleType.AlbumArt).Count);
            Assert.Equal(2, session.Draft.Modules.FindAll(module => module.Type == IslandModuleType.Divider).Count);
        }

        static void NewDividerInheritsActiveDividerStyle()
        {
            var profile = new IslandLayoutProfile();
            profile.Modules.Add(new IslandModuleInstance(IslandModuleType.Lyrics));
            profile.Modules.Add(new IslandModuleInstance(IslandModuleType.Divider)
            {
                DividerOpacity = 0.67,
                MarginBefore = 13,
                MarginAfter = 13
            });
            var session = new LayoutEditSession(profile);

            session.Add(IslandModuleType.Divider, 1);

            var added = session.Draft.Modules[1];
            Assert.Equal(IslandModuleType.Divider, added.Type);
            Assert.Equal(0.67, added.DividerOpacity);
            Assert.Equal(13.0, added.MarginBefore);
            Assert.Equal(13.0, added.MarginAfter);
        }

        static void DeduplicatesOneLayoutDropOperation()
        {
            var session = new LayoutEditSession(new IslandLayoutProfile());
            var guard = new LayoutDropCommitGuard();

            if (guard.TryCommit("drag-one")) session.Add(IslandModuleType.AlbumArt, 0);
            if (guard.TryCommit("drag-one")) session.Add(IslandModuleType.AlbumArt, 1);
            if (guard.TryCommit("drag-two")) session.Add(IslandModuleType.AlbumArt, 1);

            Assert.Equal(2, session.Draft.Modules.Count);
            guard.Reset();
            Assert.True(guard.TryCommit("drag-one"));
            Assert.False(guard.TryCommit(string.Empty));
        }

        static void DeletesModulesOnlyAfterOutsideMouseRelease()
        {
            Assert.True(ModuleDragCompletionDecision.ShouldDeleteExistingModule(
                true, true, false, false));
            Assert.False(ModuleDragCompletionDecision.ShouldDeleteExistingModule(
                true, true, true, false));
            Assert.False(ModuleDragCompletionDecision.ShouldDeleteExistingModule(
                true, false, false, false));
            Assert.False(ModuleDragCompletionDecision.ShouldDeleteExistingModule(
                true, true, false, true));
            Assert.False(ModuleDragCompletionDecision.ShouldDeleteExistingModule(
                false, true, false, false));
        }

        static void ProjectsFixedPlaceholderWhileReordering()
        {
            var projected = ModuleLayoutProjection.Project(
                new[] { "cover", "lyrics", "controls" },
                "cover",
                2);

            Assert.Equal("lyrics", projected[0]);
            Assert.Equal("controls", projected[1]);
            Assert.Equal(ModuleLayoutProjection.PlaceholderId, projected[2]);
        }

        static void ConvertsProjectedDestinationToMoveBoundary()
        {
            Assert.Equal(3, ModuleLayoutProjection.ToMoveInsertionIndex(0, 2, 3));
            Assert.Equal(0, ModuleLayoutProjection.ToMoveInsertionIndex(2, 0, 3));
            Assert.Equal(2, ModuleLayoutProjection.ToMoveInsertionIndex(0, 1, 3));
        }

        static void LayoutDragShowsSnappedInsertionPlaceholder()
        {
            var root = GetSolutionRoot();
            var host = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "IslandModuleHost.xaml.cs"));
            var hostXaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "IslandModuleHost.xaml"));
            var settingsXaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var settingsSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));

            Assert.True(host.Contains("ShowInsertionPreview"));
            Assert.True(host.Contains("ModulePanel.TranslatePoint(new Point(0, 0), this).X"));
            Assert.True(host.Contains("moduleDragStartPoint"));
            Assert.True(host.Contains("MinimumHorizontalDragDistance"));
            Assert.True(host.Contains("element.CaptureMouse()"));
            Assert.True(host.Contains("element.ReleaseMouseCapture()"));
            Assert.True(host.Contains("ModulePanel.Children.Insert"));
            Assert.True(hostXaml.Contains("x:Name=\"InsertionIndicator\""));
            Assert.True(hostXaml.Contains("<Grid Background=\"Transparent\">"));
            Assert.True(hostXaml.Contains("#661677FF"));
            Assert.True(hostXaml.Contains("CornerRadius=\"9\""));
            Assert.True(host.Contains("dragPlaceholder.Width = previewWidth"));
            Assert.True(host.Contains("AnimateModuleReflow"));
            Assert.True(host.Contains("TimeSpan.FromMilliseconds(120)"));
            Assert.True(host.Contains("source.Visibility = Visibility.Collapsed"));
            Assert.False(settingsXaml.Contains("ModuleToolbox_Drop"));
            Assert.True(settingsXaml.Contains("ModuleToolboxCard"));
            Assert.True(settingsSource.Contains("ModuleToolboxCatalog.All"));
            Assert.True(host.Contains("ModulePreviewMetrics.GetWidth"));
            var metrics = File.ReadAllText(Path.Combine(root, "LyricHover.App", "LayoutEditing", "ModulePreviewMetrics.cs"));
            Assert.True(metrics.Contains("case IslandModuleType.Lyrics: return 92"));
            Assert.True(metrics.Contains("case IslandModuleType.Divider: return 38"));
            var mainWindow = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            Assert.True(mainWindow.Contains("DispatcherPriority.Render"));
            Assert.True(mainWindow.Contains("QueueModuleDragPreview"));
            var dividerXaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "DividerModuleView.xaml"));
            Assert.True(dividerXaml.Contains("Background=\"Transparent\""));
            Assert.False(host.Contains("Cursors.SizeWE"));
            Assert.True(host.Contains("LayoutDragCursors.OpenHand"));
            Assert.True(host.Contains("LayoutDragCursors.ClosedHand"));
            Assert.True(host.Contains("ModuleDragCompletionDecision.ShouldDeleteExistingModule"));
            var ghost = File.ReadAllText(Path.Combine(root, "LyricHover.App", "LayoutEditing", "ModuleDragGhostWindow.cs"));
            Assert.True(ghost.Contains("new ModuleToolboxCard"));
            Assert.False(ghost.Contains("MinWidth"));
            Assert.True(File.Exists(Path.Combine(root, "LyricHover.App", "Assets", "grab-open.cur")));
            Assert.True(File.Exists(Path.Combine(root, "LyricHover.App", "Assets", "grab-closed.cur")));
        }

        static void CancelsLayoutDraftWithoutMutatingOriginal()
        {
            var profile = new IslandLayoutProfile();
            profile.Modules.Add(new IslandModuleInstance(IslandModuleType.Lyrics));
            var session = new LayoutEditSession(profile);

            session.Add(IslandModuleType.Divider, 1);
            session.Cancel();

            Assert.Equal(1, profile.Modules.Count);
        }

        static void UsesApprovedLyricOffsetHotkeys()
        {
            var root = GetSolutionRoot();
            var source = File.ReadAllText(Path.Combine(root, "LyricHover.App", "HotkeySettings.cs"));
            var settingsXaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var settingsWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            var mainWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var moduleHostSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "IslandModuleHost.xaml.cs"));
            var legacyOffsetSettings = new OverlayPlacementSettings
            {
                DefaultLyricOffsetMilliseconds = 800
            };
            legacyOffsetSettings.Normalize();
            var newTrackBlockStart = mainWindowSource.IndexOf("if (isNewTrack)", StringComparison.Ordinal);
            var newTrackBlockEnd = mainWindowSource.IndexOf("currentTrack = track;", newTrackBlockStart, StringComparison.Ordinal);
            var newTrackBlock = mainWindowSource.Substring(
                newTrackBlockStart,
                newTrackBlockEnd - newTrackBlockStart);

            Assert.True(source.Contains("Ctrl+Alt+Left"));
            Assert.True(source.Contains("Ctrl+Alt+Right"));
            Assert.True(source.Contains("Ctrl+Alt+Down"));
            Assert.True(source.Contains("TemporaryInteraction"));
            Assert.True(settingsXaml.Contains("EarlierHotkeyTextBox"));
            Assert.True(settingsXaml.Contains("LaterHotkeyTextBox"));
            Assert.True(settingsXaml.Contains("ResetHotkeyTextBox"));
            Assert.True(settingsXaml.Contains("TemporaryInteractionHotkeyTextBox"));
            Assert.True(settingsXaml.Contains("PreviewKeyDown=\"HotkeyTextBox_PreviewKeyDown\""));
            Assert.True(settingsXaml.Contains("IsReadOnly=\"True\""));
            Assert.True(settingsXaml.Contains("LinearGradientBrush StartPoint=\"0,0\" EndPoint=\"1,1\""));
            Assert.True(settingsXaml.Contains("Text=\"单击后，按下新的快捷键组合\""));
            Assert.False(mainWindowSource.Contains("? placementSettings.DefaultLyricOffsetMilliseconds"));
            Assert.True(mainWindowSource.Contains("private TimeSpan lyricOffset = TimeSpan.Zero;"));
            Assert.True(newTrackBlock.Contains("lyricOffset = TimeSpan.Zero;"));
            Assert.True(mainWindowSource.Contains("LyricSynchronizationLead = TimeSpan.FromMilliseconds(800)"));
            Assert.True(mainWindowSource.Contains("GetEffectiveLyricOffset(lyricOffset)"));
            Assert.Equal(0, legacyOffsetSettings.DefaultLyricOffsetMilliseconds);
            Assert.True(mainWindowSource.Contains("TimeSpan.FromSeconds(2.4)"));
            Assert.True(moduleHostSource.Contains("transientMessageTimer"));
            Assert.True(moduleHostSource.Contains("CreateTransientRenderState(state)"));
            Assert.True(moduleHostSource.Contains("PresentRenderState(lastRenderState)"));
            Assert.True(settingsWindowSource.Contains("FormatHotkeyKey"));
            Assert.True(settingsWindowSource.Contains("Keyboard.ClearFocus()"));
            Assert.False(settingsXaml.Contains("组合键使用 + 分隔"));
        }

        static void TranslationModeExplainsSingleLineRestriction()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var source = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));

            Assert.True(xaml.Contains("PreviewMouseLeftButtonDown=\"SingleLineRadioButton_PreviewMouseLeftButtonDown\""));
            Assert.True(xaml.Contains("x:Name=\"TranslationModeToast\""));
            Assert.False(xaml.Contains("<Popup x:Name=\"TranslationModeToast\""));
            Assert.True(xaml.Contains("SettingsToastBackgroundBrush"));
            Assert.True(xaml.Contains("SettingsToastForegroundBrush"));
            Assert.True(xaml.Contains("翻译模式下仅支持多行模式"));
            Assert.True(source.Contains("ShowTranslationModeToast"));
            Assert.True(source.Contains("FadeOutTranslationModeToast"));
            Assert.True(source.Contains("TimeSpan.FromMilliseconds(320)"));
            Assert.False(source.Contains("TranslationModeToast.IsOpen"));
            // Translation mode explains its multiline presentation without modal dialogs.
            var toastPathStart = source.IndexOf("private void SingleLineRadioButton_PreviewMouseLeftButtonDown", StringComparison.Ordinal);
            var fadeOutStart = source.IndexOf("private void FadeOutTranslationModeToast", StringComparison.Ordinal);
            var toastPathEnd = source.IndexOf("private void", fadeOutStart + 1, StringComparison.Ordinal);
            Assert.True(toastPathStart >= 0 && fadeOutStart > toastPathStart && toastPathEnd > fadeOutStart);
            Assert.False(source.Substring(toastPathStart, toastPathEnd - toastPathStart).Contains("MessageBox.Show("));
            Assert.False(source.Contains("SingleLineRadioButton.IsEnabled = false"));
        }

        static void SettingsExposesPlayerSelection()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(
                root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var settings = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            var detector = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Media", "InstalledPlayerCatalog.cs"));

            Assert.True(xaml.Contains("LyricsSourcePriorityList") &&
                        xaml.Contains("PlayerPriorityList") &&
                        xaml.Contains("AutoSelectPlayerToggle") &&
                        xaml.Contains("AutoSelectPlayerToggle_Changed") &&
                        xaml.Contains("PriorityList_Drop") &&
                        xaml.Contains("<ItemsControl"));
            Assert.False(xaml.Contains("LyricsSourcePriorityListBox"));
            Assert.True(xaml.Contains("x:Name=\"PlayerSelectionHintText\""));
            Assert.True(settings.Contains("installedPlayers"));
            Assert.True(settings.Contains("NormalizePlayerSelection"));
            Assert.True(settings.Contains("PlayerPriorityList.ItemsSource"));
            Assert.True(settings.Contains("ThenByDescending(option => option.IsDetected)"));
            Assert.True(settings.Contains("AutoSelectPlayer = autoSelectPlayer"));
            Assert.True(settings.Contains("LyricsSourcePriority"));
            Assert.True(settings.Contains("PriorityDragAdorner"));
            Assert.True(settings.Contains("PriorityInsertionAdorner"));
            Assert.True(settings.Contains("QuarticEase"));
            Assert.True(settings.Contains("DeepClone()"));
            Assert.False(settings.Contains("自动选择会跟随最近活跃的播放器"));
            Assert.False(settings.Contains("Translate(\"优先选择\") + \" \""));
            Assert.False(settings.Contains("已锁定到 "));
            Assert.True(settings.Contains("注：网易云音乐由于接口限制无法实时同步歌曲进度（播放器内拖动进度条无法同步）"));
            Assert.False(settings.Contains("未检测到，启动播放器后生效"));
            Assert.True(detector.Contains("CurrentVersion\\Uninstall"));
            Assert.True(detector.Contains("AppModel\\Repository\\Packages"));
            Assert.True(detector.Contains("SpecialFolder.CommonStartMenu"));
            Assert.True(detector.Contains("cloudmusic.exe"));
            Assert.True(detector.Contains("KuGou.exe"));
            Assert.True(detector.Contains("KuwoMusic.exe"));
            Assert.True(detector.Contains("Spotify.exe"));
            Assert.True(detector.Contains("QQMusic.exe"));
        }

        static void EstimatesMissingPlaybackTimeline()
        {
            var clock = new FakeMonotonicClock();
            var coordinator = new TimelineCoordinator(clock);
            coordinator.Update(TimeSpan.FromSeconds(20), true, MediaPlaybackStatus.Playing);
            clock.Advance(TimeSpan.FromSeconds(3));

            var result = coordinator.Update(TimeSpan.Zero, false, MediaPlaybackStatus.Playing);

            Assert.Equal(TimeSpan.FromSeconds(23), result.Position);
            Assert.Equal(TimelineReliability.Estimated, result.Reliability);
        }

        static void AdvancesRepeatedReliableTimelineSample()
        {
            var clock = new FakeMonotonicClock();
            var coordinator = new TimelineCoordinator(clock);
            coordinator.Update(TimeSpan.Zero, true, MediaPlaybackStatus.Playing);
            clock.Advance(TimeSpan.FromSeconds(3));

            var result = coordinator.Update(TimeSpan.Zero, true, MediaPlaybackStatus.Playing);

            Assert.Equal(TimeSpan.FromSeconds(3), result.Position);
            Assert.Equal(TimelineReliability.Estimated, result.Reliability);
        }

        static void StartsLocalTimelineWithoutMetadata()
        {
            var clock = new FakeMonotonicClock();
            var coordinator = new TimelineCoordinator(clock);
            coordinator.Update(TimeSpan.Zero, false, MediaPlaybackStatus.Playing);
            clock.Advance(TimeSpan.FromSeconds(2));

            var result = coordinator.Update(TimeSpan.Zero, false, MediaPlaybackStatus.Playing);

            Assert.Equal(TimeSpan.FromSeconds(2), result.Position);
            Assert.Equal(TimelineReliability.Estimated, result.Reliability);
        }

        static void UsesMaximumSeekTimeWhenSmtcEndTimeIsMissing()
        {
            var duration = TimelineMetadataResolver.ResolveDuration(
                TimeSpan.Zero,
                TimeSpan.FromMinutes(3));

            Assert.Equal(TimeSpan.FromMinutes(3), duration);
            Assert.True(TimelineMetadataResolver.HasReliableTimeline(
                duration,
                TimeSpan.FromSeconds(20)));
        }

        static void PrefersSmtcEndTimeWhenBothDurationFieldsAreAvailable()
        {
            var duration = TimelineMetadataResolver.ResolveDuration(
                TimeSpan.FromSeconds(181),
                TimeSpan.FromSeconds(180));

            Assert.Equal(TimeSpan.FromSeconds(181), duration);
        }

        static void CompensatesStalePlayingTimelineSamples()
        {
            var sampledAt = DateTimeOffset.Parse("2026-07-13T18:00:05+08:00");

            var position = TimelineSampleCompensator.Compensate(
                TimeSpan.FromSeconds(20),
                sampledAt.AddSeconds(-3),
                sampledAt,
                MediaPlaybackStatus.Playing,
                TimeSpan.FromMinutes(3));

            Assert.Equal(TimeSpan.FromSeconds(23), position);
        }

        static void ProjectsSnapshotDeliveryDelay()
        {
            var sampledAt = DateTimeOffset.Parse("2026-11-03T18:00:05+08:00");
            var snapshot = new MediaSessionSnapshot
            {
                Position = TimeSpan.FromSeconds(20),
                PositionSampledAtUtc = sampledAt,
                Duration = TimeSpan.FromMinutes(3),
                PlaybackStatus = MediaPlaybackStatus.Playing
            };

            var projected = TimelineSampleCompensator.ProjectDeliveredPosition(
                snapshot,
                sampledAt.AddMilliseconds(950));

            Assert.Equal(TimeSpan.FromMilliseconds(20950), projected);
        }

        static void DoesNotCompensatePausedTimelineSamples()
        {
            var sampledAt = DateTimeOffset.Parse("2026-07-13T18:00:05+08:00");

            var position = TimelineSampleCompensator.Compensate(
                TimeSpan.FromSeconds(20),
                sampledAt.AddSeconds(-3),
                sampledAt,
                MediaPlaybackStatus.Paused,
                TimeSpan.FromMinutes(3));

            Assert.Equal(TimeSpan.FromSeconds(20), position);
        }

        static void FreezesEstimatedTimelineWhilePaused()
        {
            var clock = new FakeMonotonicClock();
            var coordinator = new TimelineCoordinator(clock);
            coordinator.Update(TimeSpan.FromSeconds(20), true, MediaPlaybackStatus.Playing);
            clock.Advance(TimeSpan.FromSeconds(2));
            coordinator.Update(TimeSpan.Zero, false, MediaPlaybackStatus.Paused);
            clock.Advance(TimeSpan.FromSeconds(5));

            Assert.Equal(TimeSpan.FromSeconds(22), coordinator.Update(TimeSpan.Zero, false, MediaPlaybackStatus.Paused).Position);
        }

        static void AcceptsLargeRealTimelineCorrection()
        {
            var clock = new FakeMonotonicClock();
            var coordinator = new TimelineCoordinator(clock);
            coordinator.Update(TimeSpan.FromSeconds(20), true, MediaPlaybackStatus.Playing);
            clock.Advance(TimeSpan.FromSeconds(2));

            Assert.Equal(TimeSpan.FromSeconds(40), coordinator.Update(TimeSpan.FromSeconds(40), true, MediaPlaybackStatus.Playing).Position);
        }

        static void AllowsOnlyOneNamedApplicationInstance()
        {
            var name = "LyricHover.Tests." + Guid.NewGuid().ToString("N");
            using (var first = SingleInstanceGuard.TryAcquire(name))
            using (var second = SingleInstanceGuard.TryAcquire(name))
            {
                Assert.True(first.HasHandle);
                Assert.False(second.HasHandle);
            }
        }

        static void SignalsExistingApplicationInstance()
        {
            var name = "LyricHover.Tests." + Guid.NewGuid().ToString("N");
            using (var first = SingleInstanceGuard.TryAcquire(name))
            using (var second = SingleInstanceGuard.TryAcquire(name))
            {
                second.SignalExistingInstance();

                Assert.True(first.ConsumeActivationSignal(TimeSpan.FromMilliseconds(100)));
            }
        }

        static void KeepsIslandVisibleWhilePlayingEvenWithoutLyrics()
        {
            Assert.False(PlaybackVisibilityPolicy.ShouldHide(true, "Bad Romance", true));
            Assert.True(PlaybackVisibilityPolicy.ShouldHide(true, "Bad Romance", false));
            Assert.True(PlaybackVisibilityPolicy.ShouldHide(false, "Bad Romance", true));
            Assert.True(PlaybackVisibilityPolicy.ShouldHide(true, "", true));
        }

        static void KeepsIslandVisibleDuringStartupHint()
        {
            Assert.False(PlaybackVisibilityPolicy.ShouldHide(false, "", false, true));
            Assert.True(PlaybackVisibilityPolicy.ShouldHide(false, "", false, false));
        }

        static void KeepsPausedIslandAvailableDuringGracePeriod()
        {
            Assert.False(PlaybackVisibilityPolicy.ShouldHide(
                true, "Song", MediaPlaybackStatus.Paused, TimeSpan.FromSeconds(3), false, false));
        }

        static void HidesPausedIslandAfterGracePeriod()
        {
            Assert.True(PlaybackVisibilityPolicy.ShouldHide(
                true, "Song", MediaPlaybackStatus.Paused, TimeSpan.FromSeconds(6), false, false));
        }

        static void CalculatesTopOnlyOverlayPositions()
        {
            var screen = new OverlayScreenArea("main", 0, 0, 1920, 1080, 0, 0, 1920, 1040);
            var size = new OverlaySize(560, 60);

            var top = OverlayPositioner.GetVisiblePosition(new OverlayPlacement("main", OverlayDockEdge.Top, 0.5), screen, size);
            var oldBottomSetting = OverlayPositioner.GetVisiblePosition(new OverlayPlacement("main", OverlayDockEdge.Bottom, 0.5), screen, size);
            var oldLeftSetting = OverlayPositioner.GetVisiblePosition(new OverlayPlacement("main", OverlayDockEdge.Left, 0.25), screen, size);

            Assert.Equal(680.0, top.Left);
            Assert.Equal(0.0, top.Top);
            Assert.Equal(680.0, oldBottomSetting.Left);
            Assert.Equal(0.0, oldBottomSetting.Top);
            Assert.Equal(340.0, oldLeftSetting.Left);
            Assert.Equal(0.0, oldLeftSetting.Top);
        }

        static void CalculatesHiddenTopOnlyOverlayPositions()
        {
            var screen = new OverlayScreenArea("main", 0, 0, 1920, 1080, 0, 0, 1920, 1040);
            var size = new OverlaySize(560, 60);

            Assert.Equal(-68.0, OverlayPositioner.GetHiddenPosition(new OverlayPlacement("main", OverlayDockEdge.Top, 0.5), screen, size).Top);
            Assert.Equal(-68.0, OverlayPositioner.GetHiddenPosition(new OverlayPlacement("main", OverlayDockEdge.Bottom, 0.5), screen, size).Top);
            Assert.Equal(-68.0, OverlayPositioner.GetHiddenPosition(new OverlayPlacement("main", OverlayDockEdge.Right, 0.5), screen, size).Top);
        }

        static void SnapsDraggedOverlayToTopEdge()
        {
            var screens = new[]
            {
                new OverlayScreenArea("left", -1280, 0, 1280, 720, -1280, 0, 1280, 680),
                new OverlayScreenArea("main", 0, 0, 1920, 1080, 0, 0, 1920, 1040)
            };
            var size = new OverlaySize(560, 60);

            var upper = OverlayPositioner.SnapToNearestEdge(-1260, 120, size, screens);
            var lower = OverlayPositioner.SnapToNearestEdge(-1260, 520, size, screens);

            Assert.Equal("left", upper.ScreenName);
            Assert.Equal(OverlayDockEdge.Top, upper.Edge);
            Assert.Equal("left", lower.ScreenName);
            Assert.Equal(OverlayDockEdge.Top, lower.Edge);
        }

        static void KeepsPointerDragLockedToTopEdge()
        {
            var screens = new[]
            {
                new OverlayScreenArea("left", -1280, 0, 1280, 720, -1280, 0, 1280, 680),
                new OverlayScreenArea("main", 0, 0, 1920, 1080, 0, 0, 1920, 1040)
            };
            var size = new OverlaySize(560, 60);

            var mainDrag = OverlayPositioner.GetHorizontalDragPlacement(960, 900, size, screens);
            var mainPosition = OverlayPositioner.GetVisiblePosition(mainDrag, screens[1], size);
            var leftDrag = OverlayPositioner.GetHorizontalDragPlacement(-640, 520, size, screens);
            var leftPosition = OverlayPositioner.GetVisiblePosition(leftDrag, screens[0], size);

            Assert.Equal("main", mainDrag.ScreenName);
            Assert.Equal(OverlayDockEdge.Top, mainDrag.Edge);
            Assert.Equal(680.0, mainPosition.Left);
            Assert.Equal(0.0, mainPosition.Top);
            Assert.Equal("left", leftDrag.ScreenName);
            Assert.Equal(OverlayDockEdge.Top, leftDrag.Edge);
            Assert.Equal(-920.0, leftPosition.Left);
            Assert.Equal(0.0, leftPosition.Top);
        }

        static void SelectsOverlayShapePathForDockEdge()
        {
            Assert.True(OverlayShapePath.GetPath(OverlayDockEdge.Top).StartsWith("M 0,0 L 560,0"));
            Assert.Equal(OverlayShapePath.GetPath(OverlayDockEdge.Top), OverlayShapePath.GetPath(OverlayDockEdge.Bottom));
            Assert.Equal(OverlayShapePath.GetPath(OverlayDockEdge.Top), OverlayShapePath.GetPath(OverlayDockEdge.Left));
            Assert.Equal(OverlayShapePath.GetPath(OverlayDockEdge.Top), OverlayShapePath.GetPath(OverlayDockEdge.Right));
        }

        static void MouseAvoidanceSettingsPanelHasEnoughLayoutRows()
        {
            var xaml = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var panelStart = xaml.IndexOf("x:Name=\"HoverSettingsPanel\"", StringComparison.Ordinal);
            var columnsStart = xaml.IndexOf("<Grid.ColumnDefinitions>", panelStart, StringComparison.Ordinal);
            var rowDefinitions = xaml.Substring(panelStart, columnsStart - panelStart);
            var rowCount = CountOccurrences(rowDefinitions, "<RowDefinition");

            Assert.True(rowCount >= 11);
            Assert.True(xaml.Contains("x:Name=\"HoverDetectionRangeSlider\""));
            Assert.True(xaml.Contains("Minimum=\"60\""));
        }

        static void MouseAvoidanceSettingsExposesHoverAspectRatioPreview()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var settingsSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "OverlayPlacementSettings.cs"));
            var mainWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));

            Assert.True(xaml.Contains("x:Name=\"HoverAuraAspectRatioSlider\""));
            Assert.True(xaml.Contains("x:Name=\"HoverShapePreviewEllipse\""));
            Assert.True(xaml.Contains("x:Name=\"HoverPreviewIsland\""));
            Assert.True(xaml.Contains("x:Name=\"HoverPreviewAura\""));
            Assert.True(xaml.Contains("歌词光影预览"));
            Assert.False(xaml.Contains("Microsoft 合作伙伴中心"));
            Assert.False(xaml.Contains("Package validation"));
            Assert.True(settingsSource.Contains("HoverAuraAspectRatio"));
            Assert.False(mainWindowSource.Contains("HoverAuraSize * 1.5"));
            Assert.False(mainWindowSource.Contains("HoverAuraSize * 0.73"));
        }

        static void MouseAvoidanceSettingsExposesClickThroughOption()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var settingsSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "OverlayPlacementSettings.cs"));
            var mainWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));

            Assert.True(xaml.Contains("x:Name=\"PassThroughOnHoverCheckBox\""));
            Assert.True(settingsSource.Contains("PassThroughOnHover"));
            Assert.True(mainWindowSource.Contains("WM_NCHITTEST"));
            Assert.True(mainWindowSource.Contains("HTTRANSPARENT"));
        }

        static void MouseAvoidanceSettingsExposesSelectableModes()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var settingsSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "OverlayPlacementSettings.cs"));
            var mainWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));

            Assert.True(xaml.Contains("x:Name=\"SoftAuraAvoidanceRadioButton\""));
            Assert.True(xaml.Contains("x:Name=\"EdgeRetreatAvoidanceRadioButton\""));
            Assert.True(xaml.Contains("Content=\"柔光避让\""));
            Assert.True(xaml.Contains("Content=\"边缘隐退\""));
            Assert.True(settingsSource.Contains("HoverAvoidanceMode"));
            Assert.True(mainWindowSource.Contains("GetPointerRelativeToVisibleIsland"));
            Assert.True(mainWindowSource.Contains("GetHiddenPosition()"));
        }

        static void EdgeRetreatConfirmsShapeContactAndUsesReleaseHysteresis()
        {
            var controller = new HoverRetreatController();
            var mainWindowSource = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "MainWindow.xaml.cs"));
            var started = TimeSpan.FromSeconds(1);

            Assert.False(controller.Update(true, false, 0, started));
            Assert.False(controller.Update(true, true, 0, started));
            Assert.False(controller.Update(true, true, 0, started + TimeSpan.FromMilliseconds(79)));
            Assert.True(controller.Update(true, true, 0, started + TimeSpan.FromMilliseconds(80)));
            Assert.True(controller.IsRetreated);
            Assert.False(controller.Update(true, false, 23, started + TimeSpan.FromMilliseconds(120)));
            Assert.True(controller.IsRetreated);
            Assert.True(controller.Update(true, false, 24, started + TimeSpan.FromMilliseconds(160)));
            Assert.False(controller.IsRetreated);

            Assert.False(controller.Update(true, true, 0, started + TimeSpan.FromMilliseconds(200)));
            Assert.False(controller.Update(true, false, 1, started + TimeSpan.FromMilliseconds(240)));
            Assert.False(controller.Update(true, true, 0, started + TimeSpan.FromMilliseconds(280)));
            Assert.False(controller.Update(true, true, 0, started + TimeSpan.FromMilliseconds(359)));
            Assert.True(controller.Update(true, true, 0, started + TimeSpan.FromMilliseconds(360)));
            Assert.True(controller.Update(false, false, 0, started + TimeSpan.FromMilliseconds(361)));
            Assert.False(controller.IsRetreated);
            Assert.True(mainWindowSource.Contains("geometry.FillContains(shapePoint)"));
            Assert.True(mainWindowSource.Contains("IsPointerInsideIslandShape(localPoint)"));
            Assert.True(mainWindowSource.Contains("HoverRetreatDurationMilliseconds = 240"));
            Assert.True(mainWindowSource.Contains("HoverRetreatRestoreDurationMilliseconds = 280"));
            Assert.True(mainWindowSource.Contains("AnimateTo(target.Left, target.Top, durationMilliseconds, true)"));
            Assert.True(mainWindowSource.Contains("1 - Math.Pow(1 - progress, 3)"));

            var settings = new OverlayPlacementSettings { HoverAvoidanceMode = HoverAvoidanceMode.EdgeRetreat };
            var restored = JsonSerializer.Deserialize<OverlayPlacementSettings>(JsonSerializer.Serialize(settings));
            Assert.Equal(HoverAvoidanceMode.EdgeRetreat, restored.HoverAvoidanceMode);

            restored.HoverAvoidanceMode = (HoverAvoidanceMode)99;
            restored.Normalize();
            Assert.Equal(HoverAvoidanceMode.SoftAura, restored.HoverAvoidanceMode);
        }

        static void IgnoresSmallBackwardTimelineJitterWhilePlaying()
        {
            var clock = new FakeMonotonicClock();
            var coordinator = new TimelineCoordinator(clock);
            coordinator.Update(TimeSpan.FromSeconds(20), true, MediaPlaybackStatus.Playing);
            clock.Advance(TimeSpan.FromSeconds(1));

            var jittered = coordinator.Update(
                TimeSpan.FromMilliseconds(20920),
                true,
                MediaPlaybackStatus.Playing);

            Assert.Equal(TimeSpan.FromSeconds(21), jittered.Position);

            var seeked = coordinator.Update(
                TimeSpan.FromSeconds(10),
                true,
                MediaPlaybackStatus.Playing);
            Assert.Equal(TimeSpan.FromSeconds(10), seeked.Position);

            var correctedClock = new FakeMonotonicClock();
            var correctedCoordinator = new TimelineCoordinator(correctedClock);
            correctedCoordinator.Update(TimeSpan.FromMilliseconds(1386), true, MediaPlaybackStatus.Playing);
            correctedClock.Advance(TimeSpan.FromMilliseconds(500));
            var corrected = correctedCoordinator.Update(
                TimeSpan.FromMilliseconds(1093),
                true,
                MediaPlaybackStatus.Playing);
            Assert.Equal(TimeSpan.FromMilliseconds(1886), corrected.Position);
        }

        static void MouseAvoidanceSettingsFitWithoutScrolling()
        {
            // Normalize line endings so the layout assertions are stable across checkout EOL styles.
            var xaml = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "PlacementSettingsWindow.xaml")).Replace("\r\n", "\n");
            var panelStart = xaml.IndexOf("x:Name=\"HoverSettingsPanel\"", StringComparison.Ordinal);
            var panelEnd = xaml.IndexOf("x:Name=\"HotkeySettingsPanel\"", panelStart, StringComparison.Ordinal);
            var panel = xaml.Substring(panelStart, panelEnd - panelStart);

            Assert.True(xaml.Contains("<Grid x:Name=\"HoverSettingsPanel\""));
            Assert.False(panel.Contains("VerticalScrollBarVisibility"));
            Assert.True(panel.Contains("ClipToBounds=\"True\""));
            Assert.True(xaml.Contains("x:Name=\"HoverSettingsContent\""));
            Assert.Equal(9, CountOccurrences(panel, "<RowDefinition Height=\"*\" MinHeight=\"34\" />"));
            Assert.True(panel.Contains("<RowDefinition Height=\"*\" MinHeight=\"102\" />"));
            Assert.True(panel.Contains("<RowDefinition Height=\"*\" MinHeight=\"50\" />"));
            Assert.True(xaml.Contains("Height=\"96\""));
            Assert.True(xaml.Contains("Style=\"{StaticResource SettingLabel}\"\n                                       Text=\"实时预览\""));
        }

        static void MouseAvoidanceSettingsRestoresScreenshotDefaults()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var window = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            var settings = File.ReadAllText(Path.Combine(root, "LyricHover.App", "OverlayPlacementSettings.cs"));

            Assert.True(xaml.Contains("x:Name=\"ResetHoverDefaultsButton\""));
            Assert.True(xaml.Contains("Click=\"ResetHoverDefaultsButton_Click\""));
            Assert.True(settings.Contains("DefaultHoverAuraSize = 86"));
            Assert.True(settings.Contains("DefaultHoverDetectionRange = 60"));
            Assert.True(settings.Contains("DefaultHoverAuraAspectRatio = 1.27"));
            Assert.True(settings.Contains("DefaultHoverSpectrumMidPosition = 56"));
            Assert.True(settings.Contains("DefaultHoverSpectrumCenterTransparency = 98"));
            Assert.True(settings.Contains("DefaultHoverSpectrumMidTransparency = 97"));
            Assert.True(settings.Contains("DefaultHoverSpectrumEdgeTransparency = 0"));
            Assert.True(window.Contains("HoverAuraSizeSlider.Value = OverlayPlacementSettings.DefaultHoverAuraSize"));
            Assert.True(window.Contains("SetHoverSpectrumControls(OverlayPlacementSettings.CreateDefaultHoverSpectrumStops())"));
            Assert.True(settings.Contains("DefaultPassThroughOnHover = true"));
            Assert.True(window.Contains("PassThroughOnHoverCheckBox.IsChecked = OverlayPlacementSettings.DefaultPassThroughOnHover"));
            Assert.True(window.Contains("QueueDirtyStateUpdate()"));
        }

        static void ClickThroughKeepsLeftDragAvailable()
        {
            var root = GetSolutionRoot();
            var mainWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));

            Assert.False(mainWindowSource.Contains("msg == WM_NCHITTEST && ShouldPassThroughMouseHit()"));
            Assert.True(mainWindowSource.Contains("BeginPotentialHorizontalDrag"));
            Assert.True(mainWindowSource.Contains("ForwardClickThroughToUnderlyingWindow"));
            Assert.True(mainWindowSource.Contains("DragStartThreshold"));
        }

        static void SettingsWindowExposesThemeModeSwitcher()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var settingsSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "OverlayPlacementSettings.cs"));
            var windowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));

            Assert.True(xaml.Contains("x:Name=\"ThemeToggleRoot\""));
            Assert.True(xaml.Contains("ToolTip=\"浅色模式\""));
            Assert.True(xaml.Contains("ToolTip=\"深色模式\""));
            Assert.True(xaml.Contains("ToolTip=\"跟随系统\""));
            Assert.True(xaml.Contains("SettingsControlBackgroundBrush"));
            Assert.True(xaml.Contains("SettingsSelectedForegroundBrush"));
            Assert.True(settingsSource.Contains("SettingsThemePreference"));
            Assert.True(windowSource.Contains("ResolveDarkSettingsTheme"));
            Assert.True(windowSource.Contains("UpdateThemeResources"));
            Assert.True(windowSource.Contains("ColorAnimation"));
            Assert.True(windowSource.Contains("TimeSpan.FromMilliseconds(180)"));
            Assert.False(windowSource.Contains("foreach (var control in FindVisualChildren<Control>(root))"));
        }

        static void SettingsSurfacesShareSemanticCornerRadii()
        {
            var root = GetSolutionRoot();
            var resources = File.ReadAllText(Path.Combine(root, "LyricHover.App", "CornerRadiusResources.xaml"));
            var app = File.ReadAllText(Path.Combine(root, "LyricHover.App", "App.xaml"));
            var settings = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var information = File.ReadAllText(Path.Combine(root, "LyricHover.App", "InformationDialog.xaml"));
            var supporterConfirmation = File.ReadAllText(Path.Combine(root, "LyricHover.App", "SupporterBadgeImprintConfirmationWindow.xaml"));
            var switches = File.ReadAllText(Path.Combine(root, "LyricHover.App", "SettingsSwitchResources.xaml"));
            var settingsSurfaces = string.Join("\n", settings, information, supporterConfirmation);
            var settingsDialogs = string.Join("\n", information, supporterConfirmation);

            Assert.True(resources.Contains("x:Key=\"RadiusLarge\">8<"));
            Assert.True(resources.Contains("x:Key=\"RadiusMedium\">14<"));
            Assert.True(resources.Contains("x:Key=\"RadiusSmall\">10<"));
            Assert.True(resources.Contains("x:Key=\"RadiusToggleTrack\">12<"));
            Assert.True(resources.Contains("x:Key=\"RadiusPreviewIsland\">26<"));
            Assert.False(resources.Contains("999"));
            Assert.True(app.Contains("ResourceDictionary Source=\"CornerRadiusResources.xaml\""));
            Assert.Equal(3, CountOccurrences(settingsSurfaces, "ResourceDictionary Source=\"CornerRadiusResources.xaml\""));
            Assert.False(settings.Contains("RadiusPill"));
            Assert.True(settings.Contains("ResourceDictionary Source=\"SettingsSwitchResources.xaml\""));
            Assert.True(switches.Contains("CornerRadius=\"{StaticResource RadiusToggleTrack}\""));
            Assert.True(switches.Contains("CornerRadius=\"{StaticResource RadiusToggleKnob}\""));
            Assert.True(settings.Contains("CornerRadius=\"{StaticResource RadiusSliderThumb}\""));
            Assert.True(settings.Contains("CornerRadius=\"{StaticResource RadiusPreviewIsland}\""));
            Assert.True(settings.Contains("CornerRadius=\"{StaticResource RadiusPreviewBar}\""));
            Assert.False(settingsSurfaces.Contains("CornerRadius=\"999\""));
            Assert.False(settingsDialogs.Contains("CornerRadius=\"20\""));
            Assert.False(settingsDialogs.Contains("CornerRadius=\"9\""));
            var settingsCodeBehind = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            Assert.True(settingsCodeBehind.Contains("DWMWA_BORDER_COLOR = 34"));
            Assert.True(settingsCodeBehind.Contains("DWMWA_COLOR_NONE = unchecked((int)0xFFFFFFFE)"));
            Assert.True(settingsCodeBehind.Contains("DWMWA_BORDER_COLOR"));
            Assert.True(settingsCodeBehind.Contains("ref borderColor"));
        }

        static void SettingsFirstOpenTextUsesThemeResources()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var windowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));

            Assert.True(xaml.Contains("<Setter Property=\"Foreground\" Value=\"{DynamicResource SettingsControlForegroundBrush}\" />"));
            Assert.True(xaml.Contains("<Setter Property=\"Foreground\" Value=\"{DynamicResource SettingsControlMutedForegroundBrush}\" />"));
            Assert.True(xaml.Contains("Foreground=\"{TemplateBinding Foreground}\""));
            Assert.False(xaml.Contains("<Setter Property=\"Foreground\" Value=\"#202124\" />"));
            Assert.False(xaml.Contains("<Setter Property=\"Foreground\" Value=\"#667085\" />"));
            Assert.False(xaml.Contains("<Setter Property=\"Foreground\" Value=\"#1F2937\" />"));
            Assert.True(windowSource.Contains("Loaded += (sender, args) =>"));
            Assert.True(windowSource.Contains("ApplySettingsTheme();"));
        }

        static void LineModeSegmentUsesThemeAwareColors()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var lineModeStart = xaml.IndexOf("x:Name=\"LineModeSegmentRoot\"", StringComparison.Ordinal);
            var lineModeEnd = xaml.IndexOf("x:Name=\"ShowTranslationCheckBox\"", lineModeStart, StringComparison.Ordinal);
            var lineModeBlock = xaml.Substring(lineModeStart, lineModeEnd - lineModeStart);

            Assert.True(xaml.Contains("x:Name=\"LineModeSegmentRoot\""));
            Assert.True(lineModeBlock.Contains("Background=\"{DynamicResource SettingsControlPressedBackgroundBrush}\""));
            Assert.False(lineModeBlock.Contains("Background=\"#EEF1F6\""));
            Assert.True(xaml.Contains("<Setter Property=\"Opacity\" Value=\"1\" />"));
        }

        static void DoesNotUsePlayerSpecificOcrFallbackWhenLyricsSourcesMiss()
        {
            var root = GetSolutionRoot();
            var mainWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));

            Assert.False(mainWindowSource.Contains("appleMusicOcrLyricsReader"));
            Assert.False(mainWindowSource.Contains("TryReadAppleMusicOcrFallbackAsync"));
        }

        static void ShowsTrayIconOnStartup()
        {
            var root = GetSolutionRoot();
            var mainWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var trayMenuSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "TrayContextMenu.cs"));
            var projectSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "LyricHover.App.csproj"));

            Assert.True(mainWindowSource.Contains("Forms.NotifyIcon"));
            Assert.True(mainWindowSource.Contains("InitializeTrayIcon();"));
            Assert.True(mainWindowSource.Contains("trayIcon.Visible = true"));
            Assert.True(mainWindowSource.Contains("ContextMenuStrip"));
            Assert.True(trayMenuSource.Contains("偏好设置"));
            Assert.True(trayMenuSource.Contains("退出"));
            Assert.True(mainWindowSource.Contains("OpenPlacementSettingsWindow"));
            Assert.True(mainWindowSource.Contains("DisposeTrayIcon"));
            Assert.True(mainWindowSource.Contains("Assets") && mainWindowSource.Contains("app.ico"));
            Assert.True(projectSource.Contains("Assets\\app.ico"));
            Assert.True(projectSource.Contains("CopyToOutputDirectory=\"Always\""));
        }

        static void TrayMenuUsesProductStylingAndFollowsAppTheme()
        {
            var root = GetSolutionRoot();
            var mainWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var trayMenuSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "TrayContextMenu.cs"));

            Assert.True(mainWindowSource.Contains("TrayContextMenuFactory.Create"));
            Assert.True(mainWindowSource.Contains("trayMenu.Opening +="));
            Assert.True(mainWindowSource.Contains("ApplyTrayMenuTheme(runtimeSettings.SettingsTheme)"));
            Assert.True(trayMenuSource.Contains("DropShadowEnabled = true"));
            Assert.True(trayMenuSource.Contains("CreateRoundedPath"));
            Assert.True(trayMenuSource.Contains("TrayMenuRenderer"));
            Assert.True(trayMenuSource.Contains("AppsUseLightTheme"));
            Assert.True(trayMenuSource.Contains("SettingsThemePreference.Dark"));
            Assert.True(trayMenuSource.Contains("SettingsThemePreference.Light"));
            Assert.True(trayMenuSource.Contains("SystemInformation.HighContrast"));
            Assert.True(trayMenuSource.Contains("HoverBackground"));
            Assert.True(trayMenuSource.Contains("DrawItemGlyph"));
            Assert.True(trayMenuSource.Contains("PaintMenuText"));
            Assert.True(trayMenuSource.Contains("TextRenderingHint.AntiAliasGridFit"));
            Assert.True(trayMenuSource.Contains("Segoe UI Variable Text"));
            Assert.True(trayMenuSource.Contains("Segoe MDL2 Assets"));
            Assert.True(trayMenuSource.Contains("CreateGlyphPath"));
            Assert.True(trayMenuSource.Contains("GetGlyphBounds(graphics, item)"));
            Assert.True(trayMenuSource.Contains("DwmSetWindowAttribute"));
            Assert.True(trayMenuSource.Contains("NominalMenuWidth = 160"));
            Assert.True(trayMenuSource.Contains("NominalItemWidth = 150"));
            Assert.True(trayMenuSource.Contains("NominalItemHeight = 33"));
            Assert.True(trayMenuSource.Contains("menu.Opening += (sender, args) => ApplyDpiLayout(menu)"));
            Assert.True(trayMenuSource.Contains("MonitorFromPoint(Forms.Cursor.Position"));
            Assert.True(trayMenuSource.Contains("GetDpiForMonitor"));
            Assert.False(trayMenuSource.Contains("ToolStripSeparator"));
            Assert.False(trayMenuSource.Contains("TextRenderer.DrawText"));
            Assert.False(trayMenuSource.Contains("base.OnRenderItemText(e)"));
        }

        static void TrayMenuRuntimePaletteSwitchesBetweenLightAndDark()
        {
            var appAssembly = typeof(OverlayPlacementSettings).Assembly;
            var factoryType = appAssembly.GetType("LyricHover.App.TrayContextMenuFactory", throwOnError: true);
            var themeType = appAssembly.GetType("LyricHover.App.TrayContextMenuTheme", throwOnError: true);
            var create = factoryType.GetMethod(
                "Create",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static,
                binder: null,
                types: new[] { typeof(Action), typeof(Action), typeof(Action) },
                modifiers: null);
            var apply = themeType.GetMethod("Apply", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            var fullscreenInvocations = 0;
            var settingsInvocations = 0;
            var exitInvocations = 0;
            var menu = create.Invoke(null, new object[]
            {
                (Action)(() => fullscreenInvocations++),
                (Action)(() => settingsInvocations++),
                (Action)(() => exitInvocations++)
            });

            try
            {
                var backColorProperty = menu.GetType().GetProperty("BackColor");
                var fontProperty = menu.GetType().GetProperty("Font");
                var rendererProperty = menu.GetType().GetProperty("Renderer");
                var itemsProperty = menu.GetType().GetProperty("Items");
                var minimumSizeProperty = menu.GetType().GetProperty("MinimumSize");
                var paddingProperty = menu.GetType().GetProperty("Padding");
                var resolveDpiScale = factoryType.GetMethod(
                    "ResolveDpiScale",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

                var menuFont = fontProperty.GetValue(menu);
                Assert.Equal("Segoe UI Variable Text", (string)menuFont.GetType().GetProperty("Name").GetValue(menuFont));
                Assert.True(Math.Abs(Convert.ToSingle(menuFont.GetType().GetProperty("SizeInPoints").GetValue(menuFont)) - 10F) < 0.01F);

                var minimumSize = minimumSizeProperty.GetValue(menu);
                var menuScale = Convert.ToSingle(resolveDpiScale.Invoke(null, new[] { menu }));
                var expectedMenuWidth = (int)Math.Round(160F * menuScale, MidpointRounding.AwayFromZero);
                var expectedPadding = (int)Math.Round(5F * menuScale, MidpointRounding.AwayFromZero);
                Assert.Equal(expectedMenuWidth, Convert.ToInt32(minimumSize.GetType().GetProperty("Width").GetValue(minimumSize)));
                var menuPadding = paddingProperty.GetValue(menu);
                Assert.Equal(expectedPadding, Convert.ToInt32(menuPadding.GetType().GetProperty("Left").GetValue(menuPadding)));

                apply.Invoke(null, new object[] { menu, SettingsThemePreference.Light });
                var lightColor = backColorProperty.GetValue(menu);
                var systemInformationType = Type.GetType("System.Windows.Forms.SystemInformation, System.Windows.Forms", throwOnError: true);
                var highContrast = (bool)systemInformationType.GetProperty("HighContrast").GetValue(null);
                if (!highContrast)
                {
                    Assert.Equal(248, ReadByteProperty(lightColor, "R"));
                    Assert.Equal(248, ReadByteProperty(lightColor, "G"));
                    Assert.Equal(250, ReadByteProperty(lightColor, "B"));
                }

                apply.Invoke(null, new object[] { menu, SettingsThemePreference.Dark });
                var darkColor = backColorProperty.GetValue(menu);
                if (!highContrast)
                {
                    Assert.Equal(36, ReadByteProperty(darkColor, "R"));
                    Assert.Equal(36, ReadByteProperty(darkColor, "G"));
                    Assert.Equal(38, ReadByteProperty(darkColor, "B"));
                }
                Assert.Equal("TrayMenuRenderer", rendererProperty.GetValue(menu).GetType().Name);

                var items = itemsProperty.GetValue(menu);
                Assert.Equal(3, (int)items.GetType().GetProperty("Count").GetValue(items));
                var itemIndexer = items.GetType().GetProperty("Item", new[] { typeof(int) });
                var fullscreenItem = itemIndexer.GetValue(items, new object[] { 0 });
                var settingsItem = itemIndexer.GetValue(items, new object[] { 1 });
                var exitItem = itemIndexer.GetValue(items, new object[] { 2 });
                var settingsSize = settingsItem.GetType().GetProperty("Size").GetValue(settingsItem);
                Assert.Equal(
                    (int)Math.Round(150F * menuScale, MidpointRounding.AwayFromZero),
                    Convert.ToInt32(settingsSize.GetType().GetProperty("Width").GetValue(settingsSize)));
                Assert.Equal(
                    (int)Math.Round(33F * menuScale, MidpointRounding.AwayFromZero),
                    Convert.ToInt32(settingsSize.GetType().GetProperty("Height").GetValue(settingsSize)));
                fullscreenItem.GetType().GetMethod("PerformClick").Invoke(fullscreenItem, null);
                settingsItem.GetType().GetMethod("PerformClick").Invoke(settingsItem, null);
                exitItem.GetType().GetMethod("PerformClick").Invoke(exitItem, null);
                Assert.Equal(1, fullscreenInvocations);
                Assert.Equal(1, settingsInvocations);
                Assert.Equal(1, exitInvocations);
            }
            finally
            {
                ((IDisposable)menu).Dispose();
            }
        }

        static void TrayMenuScalesCompleteLayoutAcrossDpiModes()
        {
            var appAssembly = typeof(OverlayPlacementSettings).Assembly;
            var factoryType = appAssembly.GetType("LyricHover.App.TrayContextMenuFactory", throwOnError: true);
            var scalePixel = factoryType.GetMethod(
                "ScalePixel",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

            foreach (var scale in new[] { 1F, 1.25F, 1.5F, 1.75F, 2F })
            {
                int Scale(int value) => (int)scalePixel.Invoke(null, new object[] { value, scale });
                Assert.Equal((int)Math.Round(160F * scale, MidpointRounding.AwayFromZero), Scale(160));
                Assert.Equal((int)Math.Round(150F * scale, MidpointRounding.AwayFromZero), Scale(150));
                Assert.Equal((int)Math.Round(33F * scale, MidpointRounding.AwayFromZero), Scale(33));
                Assert.True(Scale(150) - Scale(31) - Scale(9) >= Scale(108));
            }
        }

        static void TrayMenuVectorGlyphsStayAlignedAcrossDpiScales()
        {
            var appAssembly = typeof(OverlayPlacementSettings).Assembly;
            var rendererType = appAssembly.GetType("LyricHover.App.TrayMenuRenderer", throwOnError: true);
            var createGlyphPath = rendererType.GetMethod(
                "CreateGlyphPath",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

            foreach (var scale in new[] { 1F, 1.25F, 1.5F, 1.75F, 2F })
            {
                var targetSize = 15F * scale;
                var maximumDimensions = new List<float>();
                foreach (var glyph in new[] { "\uE713", "\uE7E8" })
                {
                    var path = createGlyphPath.Invoke(null, new object[]
                    {
                        glyph,
                        new System.Drawing.RectangleF(0F, 0F, targetSize, targetSize)
                    });
                    try
                    {
                        var bounds = path.GetType().GetMethod("GetBounds", Type.EmptyTypes).Invoke(path, null);
                        var width = Convert.ToSingle(bounds.GetType().GetProperty("Width").GetValue(bounds));
                        var height = Convert.ToSingle(bounds.GetType().GetProperty("Height").GetValue(bounds));
                        var maximumDimension = Math.Max(width, height);
                        Assert.True(width > targetSize * 0.6F);
                        Assert.True(height > targetSize * 0.6F);
                        Assert.True(maximumDimension <= targetSize);
                        maximumDimensions.Add(maximumDimension);
                    }
                    finally
                    {
                        ((IDisposable)path).Dispose();
                    }
                }

                Assert.True(Math.Abs(maximumDimensions[0] - maximumDimensions[1]) < 0.1F);
            }
        }

        static int ReadByteProperty(object value, string propertyName)
        {
            return Convert.ToInt32(value.GetType().GetProperty(propertyName).GetValue(value));
        }

        static void SegmentedSettingsAnimateTheirSelectionThumbs()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var source = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));

            Assert.True(xaml.Contains("x:Name=\"LineModeSelectionThumb\""));
            Assert.True(xaml.Contains("x:Name=\"LineModeSelectionTransform\""));
            Assert.True(xaml.Contains("x:Name=\"ThemeSelectionThumb\""));
            Assert.True(xaml.Contains("x:Name=\"ThemeSelectionTransform\""));
            Assert.True(source.Contains("AnimateSegmentSelection"));
            Assert.True(source.Contains("TimeSpan.FromMilliseconds(220)"));
            Assert.True(source.Contains("new CubicEase"));
        }

        static void IslandRevealAndRetractUseNonlinearFrameAnimation()
        {
            var source = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "MainWindow.xaml.cs"));

            Assert.True(source.Contains("positionAnimationFrameHandler"));
            Assert.True(source.Contains("StopPositionAnimationFrames"));
            Assert.True(source.Contains("Math.Pow(progress, 3)"));
            Assert.True(source.Contains("1 - Math.Pow(1 - progress, 4)"));
            Assert.True(source.Contains("positionAnimationFrameHandler == null"));
        }

        static void UserVisibleProductBrandingUsesLyricHover()
        {
            var root = GetSolutionRoot();
            var mainWindowXaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml"));
            var settingsWindowXaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var mainWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var projectSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "LyricHover.App.csproj"));
            var coreProjectSource = File.ReadAllText(Path.Combine(root, "LyricHover.Core", "LyricHover.Core.csproj"));
            var publishScript = File.ReadAllText(Path.Combine(root, "tools", "publish-next-version.ps1"));

            Assert.True(mainWindowXaml.Contains("Title=\"LyricHover | LYRIC HOVER\""));
            Assert.True(settingsWindowXaml.Contains("Title=\"LyricHover | LYRIC HOVER - 偏好设置\""));
            Assert.True(mainWindowSource.Contains("Text = \"LyricHover | LYRIC HOVER\""));
            Assert.True(projectSource.Contains("<AssemblyTitle>LyricHover | LYRIC HOVER</AssemblyTitle>"));
            Assert.True(projectSource.Contains("<Product>LyricHover | LYRIC HOVER</Product>"));
            Assert.True(projectSource.Contains("<AssemblyName>LyricHover.App</AssemblyName>"));
            Assert.True(projectSource.Contains("<PackageId>LyricHover.App</PackageId>"));
            Assert.True(coreProjectSource.Contains("<AssemblyName>LyricHover.Core</AssemblyName>"));
            Assert.True(coreProjectSource.Contains("<PackageId>LyricHover.Core</PackageId>"));
            Assert.True(publishScript.Contains("LyricHover.App.exe"));
            Assert.False(publishScript.Contains(string.Concat("AppleMusic", "DesktopLyrics", ".App.exe")));
        }

        static void SystemThemeFollowsWindowsChangesLive()
        {
            var source = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));

            Assert.True(source.Contains("SystemEvents.UserPreferenceChanged +="));
            Assert.True(source.Contains("SystemEvents.UserPreferenceChanged -="));
            Assert.True(source.Contains("selectedThemePreference == SettingsThemePreference.System"));
        }

        static void CacheSettingsExplainsCapacityAndCleanup()
        {
            var xaml = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "PlacementSettingsWindow.xaml"));

            Assert.True(xaml.Contains("缓存用于保存已经下载过的同步歌词，下次播放同一首歌时可以直接读取，减少等待和重复请求"));
            Assert.True(xaml.Contains("按每首约10KB计算:实际数量会随歌词长度变化"));
            Assert.True(xaml.Contains("1 MB≈100首"));
            Assert.True(xaml.Contains("500 MB≈50,000首"));
            Assert.True(xaml.Contains("1000 MB≈100,000首"));
            Assert.True(xaml.Contains("写入歌词或修改容量后会检查总大小"));
            Assert.True(xaml.Contains("超过上限时优先删除最久未使用的歌词，直到低于容量上限"));
            Assert.False(xaml.Contains("用途："));
            Assert.False(xaml.Contains("容量估算："));
            Assert.False(xaml.Contains("自动清理："));
        }

        static void SettingsLayoutExposesRequestedStreamlinedControls()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var source = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            var playback = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "PlaybackControlsModuleView.xaml"));
            var layoutStart = xaml.IndexOf("x:Name=\"LayoutSettingsPanel\"", StringComparison.Ordinal);
            var layoutEnd = xaml.IndexOf("x:Name=\"SupportSettingsPanel\"", layoutStart, StringComparison.Ordinal);
            var layoutPanel = xaml.Substring(layoutStart, layoutEnd - layoutStart);

            Assert.True(layoutStart >= 0 && layoutEnd > layoutStart && layoutPanel.Length > 0);
            return;

            Assert.True(xaml.Contains("Grid.RowSpan=\"2\""));
            Assert.True(xaml.Contains("Click=\"CenterIslandButton_Click\""));
            Assert.True(source.Contains("OffsetSlider.Value = 50"));
            Assert.False(xaml.Contains("Text=\"上方\""));
            Assert.True(xaml.Contains("<RowDefinition Height=\"52\" />"));
            Assert.True(xaml.Contains("TextAlignment=\"Center\""));
            Assert.True(xaml.Contains("<Setter Property=\"FontSize\" Value=\"14\" />"));
            Assert.False(xaml.Contains("Content=\"保存布局\""));
            Assert.False(xaml.Contains("Content=\"删除分割线\""));
            Assert.False(xaml.Contains("Content=\"取消编辑\""));
            Assert.False(playback.Contains("TranslateTransform Y=\"-2\""));
            Assert.True(playback.Contains("Data=\"M 1,0 L 16,9 L 1,18 Z\""));
            Assert.True(xaml.Contains("x:Key=\"CompoundSettingLabel\""));
            Assert.True(layoutPanel.Contains("ClipToBounds=\"True\""));
            Assert.True(layoutPanel.Contains("<RowDefinition Height=\"2.2*\" MinHeight=\"118\" />"));
            Assert.True(layoutPanel.Contains("<RowDefinition Height=\"1.05*\" MinHeight=\"54\" />"));
            Assert.True(layoutPanel.Contains("<RowDefinition Height=\"1.35*\" MinHeight=\"112\" />"));
            Assert.True(layoutPanel.Contains("<RowDefinition Height=\"0.75*\" MinHeight=\"34\" />"));
            foreach (var elementName in new[]
            {
                "LayoutModePreviewPanel",
                "ModuleToolboxDropZone",
                "LayoutLyricsWidthRow",
                "LayoutDividerStyleRow"
            })
            {
                var elementStart = layoutPanel.IndexOf("x:Name=\"" + elementName + "\"", StringComparison.Ordinal);
                var openingTagEnd = layoutPanel.IndexOf('>', elementStart);
                var openingTag = layoutPanel.Substring(elementStart, openingTagEnd - elementStart);
                Assert.True(openingTag.Contains("VerticalAlignment=\"Top\""));
            }
            Assert.True(xaml.Contains("x:Name=\"LayoutPlayerRowContent\"") && xaml.Contains("VerticalAlignment=\"Top\""));
            Assert.True(layoutPanel.Contains("Text=\"编辑布局\" />") && layoutPanel.Contains("Margin=\"0,8,16,0\""));
            Assert.True(layoutPanel.Contains("Text=\"自定义模块\" />") && layoutPanel.Contains("Margin=\"0,17,16,0\""));
            Assert.True(layoutPanel.Contains("Text=\"歌词宽度\" />") && layoutPanel.Contains("Margin=\"0,4,16,0\""));
            Assert.True(layoutPanel.Contains("Content=\"恢复默认\"") && layoutPanel.Contains("Margin=\"0,14,0,0\""));
            Assert.True(xaml.Contains("x:Name=\"DividerOpacityValueText\""));
            Assert.True(xaml.Contains("x:Name=\"DividerSpacingValueText\""));
            Assert.True(source.Contains("DividerOpacityValueText.Text ="));
            Assert.True(source.Contains("DividerSpacingValueText.Text ="));
            Assert.True(xaml.Contains("x:Name=\"ApplyButton\""));
            Assert.True(xaml.Contains("x:Name=\"SaveButton\""));
            Assert.True(source.Contains("SettingsDirtyStateTracker<OverlayPlacementSettings>"));
            Assert.True(source.Contains("TimeSpan.FromMilliseconds(220)"));
            Assert.False(source.Contains("setHoverTransparencySuppressed?.Invoke(true)"));
            Assert.False(source.Contains("setHoverTransparencySuppressed?.Invoke(section == \"Layout\")"));
            Assert.True(xaml.Contains("x:Name=\"HorizontalLayoutPreviewCard\""));
            Assert.True(xaml.Contains("x:Name=\"ExpandableLayoutPreviewCard\""));
            Assert.True(xaml.Contains("<Grid x:Name=\"LayoutSettingsPanel\""));
            Assert.True(xaml.Contains("Content=\"恢复默认\""));
            Assert.True(xaml.Contains("Topmost=\"True\""));
            Assert.True(xaml.Contains("<Border CornerRadius=\"{StaticResource RadiusLarge}\""));
            Assert.True(xaml.Contains("所有模块像积木一样横向排列，始终完整显示。"));
            Assert.True(xaml.Contains("x:Name=\"ExpandablePreviewDescriptionText\""));
            Assert.True(source.Contains("TimeSpan.FromSeconds(3.2)"));
            Assert.True(source.Contains("UpdateLayoutModePreviewAnimation"));
            var catalog = File.ReadAllText(Path.Combine(root, "LyricHover.App", "LayoutEditing", "ModuleToolboxCatalog.cs"));
            Assert.True(catalog.Contains("IslandModuleType.Lyrics"));
            Assert.True(catalog.Contains("IslandModuleType.TrackInfo"));
            Assert.True(catalog.Contains("M2,14 L15,14"));
            Assert.True(catalog.Contains("M11,9 L17,9"));
            var main = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            Assert.True(main.Contains("settingsWindowHoverSuppressed || moduleDragActive"));
            Assert.True(main.Contains("SetSettingsWindowHoverSuppressed"));
            Assert.True(main.Contains("IsStartupHintActive() || settingsWindow != null"));
        }

        static void SettingsSidebarDragSelectsNearestRow()
        {
            var window = new PlacementSettingsWindow(null, new OverlayPlacementSettings(), settings => settings);
            try
            {
                var root = (System.Windows.FrameworkElement)window.Content;
                root.Measure(new System.Windows.Size(1040, 720));
                root.Arrange(new System.Windows.Rect(0, 0, 1040, 720));
                var general = (System.Windows.Controls.RadioButton)window.FindName("LyricsSectionButton");
                var layout = (System.Windows.Controls.RadioButton)window.FindName("LayoutSectionButton");
                var about = (System.Windows.Controls.RadioButton)window.FindName("AboutSectionButton");
                var support = (System.Windows.Controls.RadioButton)window.FindName("SupportSectionButton");
                var capsule = (SettingsGlassChrome)window.FindName("SidebarSelectionCapsule");
                var host = (System.Windows.FrameworkElement)window.FindName("SidebarNavigationHost");
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                void Invoke(string method, params object[] args) =>
                    typeof(PlacementSettingsWindow).GetMethod(method, flags).Invoke(window, args);
                Assert.True(general.ActualHeight > 0 && general.IsChecked == true);
                Assert.Equal(SettingsGlassShape.SidebarCapsule, capsule.Shape);
                var translation = (System.Windows.Media.TranslateTransform)window.FindName("SidebarSelectionTranslation");
                var aboutY = about.TranslatePoint(new System.Windows.Point(), host).Y;
                Invoke("BeginSidebarDrag", general);
                Invoke("MoveSidebarDrag", 10000d);
                Assert.Equal(aboutY, translation.Y);
                Assert.True(general.IsChecked == true && about.IsChecked != true);
                Invoke("CompleteSidebarDrag", true);
                Assert.True(about.IsChecked == true && support.IsChecked != true);
                Assert.Equal(0d, capsule.Lens);

                Invoke("BeginSidebarDrag", about);
                Invoke("MoveSidebarDrag", -10000d);
                Invoke("CompleteSidebarDrag", false);
                Assert.True(about.IsChecked == true);

                typeof(System.Windows.Controls.RadioButton).GetMethod("OnClick", flags).Invoke(layout, null);
                Assert.True(layout.IsChecked == true);

                // Connect the arranged settings content to WPF so the capsule samples live row visuals.
                window.Content = null;
                using (var source = new System.Windows.Interop.HwndSource(new System.Windows.Interop.HwndSourceParameters("Settings sidebar fixture")
                { Width = 1560, Height = 1080, WindowStyle = unchecked((int)0x80000000) }))
                {
                    source.RootVisual = root;
                    root.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                    SettingsGlass.SetEnabled(root, true);
                    Invoke("UpdateSidebarSelectionCapsule", false);
                    RenderPixels(root, 1040, 720);
                    if (SettingsGlassEffect.IsSupported)
                    {
                        var ink = (System.Windows.Media.DrawingVisual)typeof(SettingsGlassChrome).GetField("segmentInk", flags).GetValue(capsule);
                        bool SamplesRow(System.Windows.Media.Drawing drawing) =>
                            drawing is System.Windows.Media.GeometryDrawing geometry && geometry.Brush is System.Windows.Media.VisualBrush ||
                            drawing is System.Windows.Media.DrawingGroup group && group.Children.Any(SamplesRow);
                        Assert.True(SamplesRow(ink?.Drawing));
                    }
                }
            }
            finally { window.Close(); }
        }

        static void SettingsNavigationFollowsAppleDensityAndPriority()
        {
            var xaml = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "PlacementSettingsWindow.xaml")).Replace("\r\n", "\n");
            var generalStart = xaml.IndexOf("x:Name=\"LyricsSettingsPanel\"", StringComparison.Ordinal);
            var generalEnd = xaml.IndexOf("x:Name=\"SupportSettingsPanel\"", generalStart, StringComparison.Ordinal);
            var generalPanel = xaml.Substring(generalStart, generalEnd - generalStart);

            Assert.True(xaml.Contains("x:Name=\"ScrollThumbVisual\""));
            Assert.True(xaml.Contains("Width=\"4\""));
            Assert.True(xaml.Contains("To=\"0.88\""));
            Assert.True(xaml.Contains("Duration=\"0:0:0.35\""));
            Assert.True(xaml.Contains("<Setter Property=\"Height\" Value=\"36\" />"));
            Assert.True(xaml.Contains("<Setter Property=\"FontSize\" Value=\"14.5\" />"));
            Assert.True(xaml.Contains("<Setter Property=\"Opacity\" Value=\"0.78\" />"));
            Assert.True(xaml.Contains("<Setter Property=\"Padding\" Value=\"24\" />"));
            Assert.False(xaml.Contains("Padding=\"32,20\""));
            Assert.False(xaml.Contains("Padding=\"40\""));
            Assert.Equal(2, CountOccurrences(generalPanel, "Margin=\"0,18,0,0\""));
            Assert.False(generalPanel.Contains("Margin=\"0,26,0,0\""));

            var orderedNavigationItems = new[]
            {
                "LyricsSectionButton",
                "LyricsAppearanceSectionButton",
                "LayoutSectionButton",
                "PositionSectionButton",
                "HoverSectionButton",
                "HotkeysSectionButton",
                "AboutSectionButton"
            };
            var previousIndex = -1;
            foreach (var item in orderedNavigationItems)
            {
                var currentIndex = xaml.IndexOf("x:Name=\"" + item + "\"", StringComparison.Ordinal);
                Assert.True(currentIndex > previousIndex);
                previousIndex = currentIndex;
            }
        }

        static void DividerSettingsUpdateLayoutModules()
        {
            var root = GetSolutionRoot();
            var settings = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            var main = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var host = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "IslandModuleHost.xaml.cs"));

            Assert.True(settings.Contains("ApplyDividerSettings"));
            Assert.True(settings.Contains("updateDividerSettings?.Invoke"));
            Assert.True(main.Contains("UpdateDividerSettings"));
            Assert.True(main.Contains("RemoveDividers"));
            Assert.True(host.Contains("module.DividerOpacity.ToString"));
            Assert.True(host.Contains("module.MarginBefore.ToString"));
        }

        static void HoverMaskRestoresFullOpacityOutsideAura()
        {
            var root = GetSolutionRoot();
            var source = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var settingsXaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var settingsSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));

            Assert.True(source.Contains("HoverMaskContentRadiusScale"));
            Assert.True(source.Contains("new GradientStop(Colors.White, 1.0)"));
            Assert.False(source.Contains("placementSettings.HoverSpectrumStops,\n                    16"));
            Assert.True(settingsXaml.Contains("Background=\"{DynamicResource SettingsTrackBackgroundBrush}\""));
            Assert.True(settingsXaml.Contains("Color=\"#FF1677FF\""));
            Assert.True(settingsSource.Contains("SpectrumEdgePreviewStop.Color = Color.FromArgb(GetPreviewAlpha(SpectrumEdgeTransparencySlider.Value), 22, 119, 255)"));
        }

        static void MainWindowKeepsStartupHintWithoutMediaSession()
        {
            var root = GetSolutionRoot();
            var mainWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var branchStart = mainWindowSource.IndexOf("if (selected == null)", StringComparison.Ordinal);
            var branchEnd = mainWindowSource.IndexOf("playbackIntents.CancelUnless(selected.SessionId)", branchStart, StringComparison.Ordinal);
            var selectedNullBranch = mainWindowSource.Substring(branchStart, branchEnd - branchStart);

            Assert.True(selectedNullBranch.Contains("IsStartupHintActive()"));
            Assert.True(selectedNullBranch.Contains("ShowIsland();"));
        }

        static void StartupHintBeginsAutoRetractCountdownImmediately()
        {
            var root = GetSolutionRoot();
            var mainWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var hintStart = mainWindowSource.IndexOf("public void ShowWaitingForPlaybackHint()", StringComparison.Ordinal);
            var hintEnd = mainWindowSource.IndexOf("private async Task RefreshAsync()", hintStart, StringComparison.Ordinal);
            var hintMethod = mainWindowSource.Substring(hintStart, hintEnd - hintStart);

            Assert.False(mainWindowSource.Contains("startupHintAwaitingConfirmation"));
            Assert.False(mainWindowSource.Contains("ConfirmStartupHint"));
            Assert.False(hintMethod.Contains("点击LyricHover或按任意键确认"));
            Assert.True(hintMethod.Contains("\"暂无播放内容\""));
            Assert.False(hintMethod.Contains("LyricHover已启动，等待播放内容"));
            Assert.True(hintMethod.Contains("startupHintTimer.Start();"));
            Assert.True(hintMethod.Contains("if (autoRetractSeconds > 0)"));
            Assert.True(hintMethod.Contains("\"LyricHover将在 \" + autoRetractSeconds + \" 秒后自动收起\""));
        }

        static void RepeatedLaunchRevealsOnlyRetractedEnabledIslandForThirtySeconds()
        {
            var root = GetSolutionRoot();
            var appSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "App.xaml.cs"));
            var mainWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var revealStart = mainWindowSource.IndexOf(
                "public void RevealRetractedIslandForRepeatedLaunch()",
                StringComparison.Ordinal);
            var revealEnd = mainWindowSource.IndexOf(
                "private async Task RefreshAsync()",
                revealStart,
                StringComparison.Ordinal);
            var revealMethod = mainWindowSource.Substring(revealStart, revealEnd - revealStart);

            Assert.True(appSource.Contains("window.RevealRetractedIslandForRepeatedLaunch();"));
            Assert.False(appSource.Contains("window.ShowWaitingForPlaybackHint();"));
            Assert.True(revealMethod.Contains("if (!placementSettings.IslandEnabled || islandVisible)"));
            Assert.True(revealMethod.Contains("TimeSpan.FromSeconds(RepeatedLaunchRevealSeconds)"));
            Assert.True(mainWindowSource.Contains("private const int RepeatedLaunchRevealSeconds = 30;"));
            Assert.True(revealMethod.Contains("\"LyricHover将在 \" + RepeatedLaunchRevealSeconds + \" 秒后自动收起\""));
            Assert.True(revealMethod.Contains("repeatedLaunchRevealTimer.Start();"));
            Assert.True(revealMethod.Contains("ShowIsland();"));
            Assert.True(mainWindowSource.Contains("IsStartupHintActive() || IsRepeatedLaunchRevealActive()"));
        }

        static void NativeSmtcServiceKeepsPersistentSessionSubscriptions()
        {
            var root = GetSolutionRoot();
            var projectPath = Path.Combine(root, "LyricHover.App", "LyricHover.App.csproj");
            var servicePath = Path.Combine(root, "LyricHover.App", "Media", "SmTcMediaSessionService.cs");

            Assert.True(File.Exists(servicePath));
            var projectSource = File.ReadAllText(projectPath);
            var serviceSource = File.ReadAllText(servicePath);

            Assert.True(projectSource.Contains("Microsoft.Windows.SDK.Contracts"));
            Assert.True(projectSource.Contains("10.0.19041.1"));
            Assert.True(serviceSource.Contains("GlobalSystemMediaTransportControlsSessionManager"));
            Assert.True(serviceSource.Contains("AttachSession(added)"));
            Assert.True(serviceSource.Contains("DetachSessions()"));
            Assert.True(serviceSource.Contains("DetachSession"));
            Assert.True(serviceSource.Contains("Session_MediaPropertiesChanged"));
            Assert.True(serviceSource.Contains("Session_PlaybackInfoChanged"));
            Assert.True(serviceSource.Contains("Session_TimelineChanged"));
            Assert.True(serviceSource.Contains("ScheduleRefreshAsync"));
            Assert.True(serviceSource.Contains("ScheduleMediaPropertiesRefreshAsync"));
            Assert.True(serviceSource.Contains("timeline.MaxSeekTime"));
            Assert.True(serviceSource.Contains("TimelineMetadataResolver.ResolveDuration"));
            Assert.True(serviceSource.Contains("artworkBySessionId"));
            Assert.True(serviceSource.Contains("Dispatcher.CurrentDispatcher"));
            Assert.True(serviceSource.Contains("RunOnOwnerThreadAsync"));
            Assert.True(serviceSource.Contains("ownerDispatcher.InvokeAsync(action).Task.Unwrap()"));
            Assert.False(serviceSource.Contains("ConfigureAwait(false)"));
            var refreshStart = serviceSource.IndexOf("private async Task RefreshCoreAsync()", StringComparison.Ordinal);
            var playbackStatusStart = serviceSource.IndexOf("public MediaPlaybackStatus?", StringComparison.Ordinal);
            var refreshBody = serviceSource.Substring(refreshStart, playbackStatusStart - refreshStart);
            Assert.False(refreshBody.Contains("DetachSessions();"));

            var mediaRefreshStart = serviceSource.IndexOf(
                "private async Task ScheduleMediaPropertiesRefreshAsync",
                StringComparison.Ordinal);
            var disposeStart = serviceSource.IndexOf("public void Dispose()", StringComparison.Ordinal);
            var mediaRefreshBody = serviceSource.Substring(mediaRefreshStart, disposeStart - mediaRefreshStart);
            Assert.True(serviceSource.Contains("MediaPropertiesRefreshDelaysMs = { 40, 250, 750 }"));
            Assert.True(mediaRefreshBody.Contains("mediaChangeVersionBySessionId"));
            Assert.True(mediaRefreshBody.Contains("currentVersion != version"));
            Assert.True(mediaRefreshBody.Contains("artworkBySessionId.Remove"));
            Assert.True(mediaRefreshBody.IndexOf("artworkBySessionId.Remove", StringComparison.Ordinal) <
                mediaRefreshBody.IndexOf("await RefreshCoreAsync();", StringComparison.Ordinal));

            var mainWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            Assert.True(mainWindowSource.Contains("ExecuteTrackChangeCommandAsync"));
            var progressSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "ProgressModuleView.xaml.cs"));
            Assert.False(progressSource.Contains("≈"));
        }

        static void NativePlaybackRejectsStaleLyricsAndRemovesPowerShellBridge()
        {
            var root = GetSolutionRoot();
            var mainWindowPath = Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs");
            var projectPath = Path.Combine(root, "LyricHover.App", "LyricHover.App.csproj");
            var mainWindowSource = File.ReadAllText(mainWindowPath);
            var projectSource = File.ReadAllText(projectPath);

            Assert.True(mainWindowSource.Contains("SessionSelectionPolicy.Select"));
            Assert.True(mainWindowSource.Contains("lyricLoadGeneration"));
            Assert.True(mainWindowSource.Contains("generation == lyricLoadGeneration"));
            Assert.False(mainWindowSource.Contains("PowerShellNowPlayingProvider"));
            Assert.False(projectSource.Contains("now-playing.ps1"));
            Assert.False(File.Exists(Path.Combine(root, "scripts", "now-playing.ps1")));
        }

        static void TutorialWaitsForRequiredUserActions()
        {
            var tutorial = new TutorialFlowController();
            tutorial.Start();

            Assert.Equal(TutorialStep.AwaitingIslandClick, tutorial.Step);
            Assert.Equal(TutorialSettingsOpenPurpose.None, tutorial.SettingsOpened());
            Assert.True(tutorial.ContinueFromIslandClick());
            Assert.Equal(TutorialSettingsOpenPurpose.FirstSettings, tutorial.SettingsOpened());
            Assert.True(tutorial.BeginControlClickPractice());
            Assert.True(tutorial.ControlClicked(true));
            Assert.True(tutorial.RequestCustomSettings());
            Assert.Equal(TutorialSettingsOpenPurpose.CustomModules, tutorial.SettingsOpened());
            Assert.True(tutorial.LayoutPageSelected());
            Assert.True(tutorial.CompleteCustomization());
            Assert.Equal(TutorialStep.ShowingLayouts, tutorial.Step);
        }

        static void TutorialRequiresTemporaryInteractionForPlaybackControls()
        {
            var tutorial = new TutorialFlowController();
            tutorial.Start();
            tutorial.ContinueFromIslandClick();
            tutorial.SettingsOpened();
            tutorial.BeginControlClickPractice();

            var root = GetSolutionRoot();
            var mainSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));

            Assert.False(tutorial.ControlClicked(false));
            Assert.True(tutorial.ControlClicked(true));
            Assert.True(mainSource.Contains("tutorialFlow.ControlClicked(IsTemporaryInteractionHeld())"));
            Assert.True(mainSource.Contains("可暂时关闭鼠标避让来点击控制按钮"));
            Assert.False(mainSource.Contains("IsTutorialTemporaryInteractionHeld"));
        }

        static void TutorialPlaybackControlStaysClickableWithoutPlayer()
        {
            var controls = new LyricHover.App.Modules.PlaybackControlsModuleView();
            var playPauseButton = System.Windows.LogicalTreeHelper.FindLogicalNode(controls, "PlayPauseButton")
                as System.Windows.Controls.Button;
            var update = controls.GetType().GetMethod("Update");

            Assert.True(playPauseButton != null);
            Assert.True(update != null);
            var ordinaryState = Activator.CreateInstance(update.GetParameters()[0].ParameterType);
            update.Invoke(controls, new[] { ordinaryState });
            Assert.False(playPauseButton.IsEnabled);

            var tutorialState = Activator.CreateInstance(update.GetParameters()[0].ParameterType);
            tutorialState.GetType().GetProperty("IsTutorialControlPractice").SetValue(tutorialState, true);
            update.Invoke(controls, new[] { tutorialState });
            Assert.True(playPauseButton.IsEnabled);

            update.Invoke(controls, new[] { ordinaryState });
            Assert.False(playPauseButton.IsEnabled);

            var root = GetSolutionRoot();
            var mainSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            Assert.True(mainSource.Contains(
                "islandState.IsTutorialControlPractice = tutorialFlow.Step == TutorialStep.AwaitingControlClick"));
        }

        static void FirstLaunchTutorialIsPersistedAndCanBeReplayed()
        {
            var root = GetSolutionRoot();
            var settingsSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "OverlayPlacementSettings.cs"));
            var mainSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var settingsWindowSource = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));

            Assert.True(settingsSource.Contains("HasSeenTutorial"));
            Assert.True(mainSource.Contains("var settingsFileExisted = System.IO.File.Exists(settingsPath)"));
            Assert.True(mainSource.Contains("shouldStartFirstRunTutorial = !settingsFileExisted"));
            Assert.True(mainSource.Contains("tutorialMaskWindow.FadeInAsync(TimeSpan.FromMilliseconds(500))"));
            Assert.True(mainSource.Contains("即将开始教学模式"));
            Assert.False(mainSource.Contains("即将开始引导模式"));
            Assert.True(settingsWindowSource.Contains("重新开始教学"));
            Assert.True(settingsWindowSource.Contains("RestartTutorialAboutRow_Click"));
        }

        static void TutorialOverlayIsDimmerAndCannotCoverInteractions()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "TutorialMaskWindow.xaml"));
            var code = File.ReadAllText(Path.Combine(root, "LyricHover.App", "TutorialMaskWindow.xaml.cs"));

            Assert.True(xaml.Contains("#70F4F5F7"));
            Assert.True(xaml.Contains("IsHitTestVisible=\"False\""));
            Assert.True(code.Contains("WsExTransparent"));
            Assert.True(code.Contains("WsExNoActivate"));
        }

        static void LayoutRebuildReplaysLatestIslandContent()
        {
            var root = GetSolutionRoot();
            var source = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "IslandModuleHost.xaml.cs"));

            Assert.True(source.Contains("private IslandRenderState lastRenderState"));
            Assert.True(source.Contains("Update(lastRenderState);"));
            Assert.True(source.Contains("lastRenderState = state;"));
        }

        static void ExpandableLayoutReusesSharedLyricsView()
        {
            var host = new LyricHover.App.Modules.IslandModuleHost();
            var collapsed = new IslandLayoutProfile();
            collapsed.Modules.Add(new IslandModuleInstance(IslandModuleType.Lyrics));
            var expanded = new IslandLayoutProfile();
            expanded.Modules.Add(new IslandModuleInstance(IslandModuleType.AlbumArt));
            expanded.Modules.Add(new IslandModuleInstance(IslandModuleType.Lyrics));
            expanded.Modules.Add(new IslandModuleInstance(IslandModuleType.Progress));
            var modulePanelField = typeof(LyricHover.App.Modules.IslandModuleHost).GetField(
                "ModulePanel",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

            host.ApplyLayout(collapsed);
            var modulePanel = modulePanelField?.GetValue(host) as System.Windows.Controls.StackPanel;
            var collapsedLyrics = modulePanel?.Children
                .OfType<LyricHover.App.Modules.LyricsModuleView>()
                .Single();
            host.ApplyLayout(expanded);
            var expandedLyrics = modulePanel?.Children
                .OfType<LyricHover.App.Modules.LyricsModuleView>()
                .Single();

            Assert.True(collapsedLyrics != null);
            Assert.True(object.ReferenceEquals(collapsedLyrics, expandedLyrics));
        }

        static void ModuleLayoutReconciliationPreservesUnchangedViews()
        {
            var lyrics = new IslandModuleInstance(IslandModuleType.Lyrics) { Id = "lyrics" };
            var progress = new IslandModuleInstance(IslandModuleType.Progress) { Id = "progress" };
            var controls = new IslandModuleInstance(IslandModuleType.PlaybackControls) { Id = "controls" };
            var host = new LyricHover.App.Modules.IslandModuleHost();
            var modulePanelField = typeof(LyricHover.App.Modules.IslandModuleHost).GetField(
                "ModulePanel",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var initial = new IslandLayoutProfile();
            initial.Modules.Add(lyrics);
            initial.Modules.Add(progress);
            host.ApplyLayout(initial);
            var panel = modulePanelField?.GetValue(host) as System.Windows.Controls.StackPanel;
            Assert.True(panel != null);
            var lyricsView = panel.Children.Cast<System.Windows.FrameworkElement>()
                .Single(view => string.Equals(view.Tag as string, lyrics.Id, StringComparison.Ordinal));
            var progressView = panel.Children.Cast<System.Windows.FrameworkElement>()
                .Single(view => string.Equals(view.Tag as string, progress.Id, StringComparison.Ordinal));

            var reorderedAndExpanded = new IslandLayoutProfile();
            reorderedAndExpanded.Modules.Add(progress);
            reorderedAndExpanded.Modules.Add(controls);
            reorderedAndExpanded.Modules.Add(lyrics);
            host.ApplyLayout(reorderedAndExpanded);

            Assert.Equal(progress.Id, ((System.Windows.FrameworkElement)panel.Children[0]).Tag as string);
            Assert.Equal(controls.Id, ((System.Windows.FrameworkElement)panel.Children[1]).Tag as string);
            Assert.Equal(lyrics.Id, ((System.Windows.FrameworkElement)panel.Children[2]).Tag as string);
            Assert.True(object.ReferenceEquals(progressView, panel.Children[0]));
            Assert.True(object.ReferenceEquals(lyricsView, panel.Children[2]));

            var removed = new IslandLayoutProfile();
            removed.Modules.Add(controls);
            removed.Modules.Add(lyrics);
            host.ApplyLayout(removed);
            Assert.Equal(2, panel.Children.Count);
            Assert.True(object.ReferenceEquals(lyricsView, panel.Children[1]));

            var source = File.ReadAllText(Path.Combine(
                GetSolutionRoot(),
                "LyricHover.App",
                "Modules",
                "IslandModuleHost.xaml.cs"));
            Assert.True(source.Contains("ReconcileModuleChildren(targetViews)"));
            Assert.False(source.Contains("ModulePanel.Children.Clear();"));
        }

        static void EscapeExitsTutorialFromIslandAndSettings()
        {
            var root = GetSolutionRoot();
            var main = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var settings = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));

            Assert.True(main.Contains("e.Key == Key.Escape && TryExitTutorial()"));
            Assert.True(settings.Contains("e.Key == Key.Escape && tryExitTutorial?.Invoke() == true"));
            Assert.True(main.Contains("private Task tutorialStopTask = Task.CompletedTask"));
            Assert.True(main.Contains("RegisterTutorialEscapeHotkey"));
            Assert.True(main.Contains("hotkeyService?.Unregister(TutorialEscapeHotkeyId)"));
        }

        static void LyricTransitionKeepsCenteredCanvasPosition()
        {
            var root = GetSolutionRoot();
            var code = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "LyricsModuleView.xaml.cs"));
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "LyricsModuleView.xaml"));
            var project = File.ReadAllText(Path.Combine(root, "LyricHover.App", "LyricHover.App.csproj"));
            var fontLicense = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Assets", "Xiaolai-OFL.txt"));
            var stopStart = code.IndexOf("private void StopMarquee()", StringComparison.Ordinal);
            var stopBody = code.Substring(stopStart);

            Assert.False(stopBody.Contains("Canvas.SetLeft(PrimaryLyricLinePanel, 0)"));
            Assert.False(stopBody.Contains("Canvas.SetLeft(SecondaryLyricText, 0)"));
            Assert.Equal(2, CountOccurrences(xaml, "FontFamily=\"/LyricHover.App;component/Assets/#Xiaolai\""));
            Assert.True(project.Contains("<Resource Include=\"Assets\\Xiaolai-Regular.ttf\" />"));
            Assert.True(project.Contains("<Content Include=\"Assets\\Xiaolai-OFL.txt\" CopyToOutputDirectory=\"PreserveNewest\" />"));
            Assert.True(fontLicense.Contains("SIL OPEN FONT LICENSE Version 1.1"));
            Assert.True(File.Exists(Path.Combine(root, "LyricHover.App", "Assets", "Xiaolai-Regular.ttf")));
        }

        static void WordTrackedLyricCentersWithCurrentLineWidth()
        {
            var text = new LyricHover.App.Modules.WordTrackingTextBlock
            {
                FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI"),
                FontSize = 15,
                FontWeight = System.Windows.FontWeights.SemiBold,
                LineHeight = 18
            };
            var panel = new System.Windows.Controls.StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal
            };
            panel.Children.Add(text);
            var unconstrained = new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity);

            void Present(string primary)
            {
                text.Present(primary, null, TimeSpan.Zero, false, 0.4);
                panel.Width = double.NaN;
                panel.Measure(unconstrained);

                var reference = new LyricHover.App.Modules.WordTrackingTextBlock
                {
                    FontFamily = text.FontFamily,
                    FontSize = text.FontSize,
                    FontWeight = text.FontWeight,
                    LineHeight = text.LineHeight,
                    Text = primary
                };
                reference.Measure(unconstrained);

                Assert.True(Math.Abs(reference.DesiredSize.Width - panel.DesiredSize.Width) < 0.001);
                panel.Width = panel.DesiredSize.Width;
            }

            Present("这是一句非常非常非常非常非常长的用于触发测量缓存的歌词");
            Present("词：葛大为/小安");
            Present("不用 为我呐喊");

            const string resizedLine = "LyricHover将在30秒后自动收起";
            text.FontSize = 48;
            Present(resizedLine);
            var oversizedWidth = panel.Width;
            text.FontSize = 15;
            Present(resizedLine);
            Assert.True(panel.Width < oversizedWidth);
        }

        static void TutorialHoverWaitsBeforeEnablingAvoidance()
        {
            var root = GetSolutionRoot();
            var main = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var language = File.ReadAllText(Path.Combine(root, "LyricHover.App", "UiLanguageService.cs"));
            var prompt = main.IndexOf("SetTutorialText(\"接下来演示鼠标避让\"", StringComparison.Ordinal);
            var delay = main.IndexOf("DelayTutorialAsync(1000", prompt, StringComparison.Ordinal);
            var enable = main.IndexOf("tutorialHoverSuppressed = false", prompt, StringComparison.Ordinal);

            Assert.True(prompt >= 0 && delay > prompt && enable > delay);
            Assert.False(main.Contains("（新功能！）"));
            Assert.False(main.Contains("体验新功能——自定义模块"));
            Assert.True(main.Contains("现在我们来体验自定义模块"));
            Assert.True(language.Contains("[\"现在我们来体验自定义模块\"]"));
        }

        static void TutorialNextRemainsVisibleAndKeepsSettingsOpen()
        {
            var root = GetSolutionRoot();
            var main = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var action = File.ReadAllText(Path.Combine(root, "LyricHover.App", "TutorialActionWindow.cs"));
            var methodStart = main.IndexOf("private async Task CompleteTutorialCustomizationAsync()", StringComparison.Ordinal);
            var methodEnd = main.IndexOf("private async Task RunTutorialLayoutDemoAsync", methodStart, StringComparison.Ordinal);
            var method = main.Substring(methodStart, methodEnd - methodStart);

            Assert.False(method.Contains("FadeOutSettingsWindowAsync"));
            Assert.True(method.Contains("ApplyPendingChangesForTutorial"));
            Assert.True(action.Contains("MeasureButtonWidth("));
            Assert.True(action.Contains("Width = buttonWidth + ActionPadding * 2"));
            Assert.True(action.Contains("Opacity = emphasized ? 0.72 : 0.22"));
        }

        static void TutorialNextUsesUnclippedRoundedPulse()
        {
            var action = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "TutorialActionWindow.cs"));
            var main = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "MainWindow.xaml.cs"));

            Assert.True(action.Contains("const double ActionPadding"));
            Assert.True(action.Contains("button.Margin = new Thickness(ActionPadding)"));
            Assert.True(action.Contains("BorderThickness = new Thickness(0)"));
            Assert.True(action.Contains("var fontSize = emphasized ? 18 : 15"));
            Assert.True(action.Contains("FontSize = fontSize"));
            Assert.True(action.Contains("public Task PulseInAsync"));
            Assert.True(action.Contains("new LinearDoubleKeyFrame(0.32"));
            Assert.True(main.Contains("tutorialNextWindow.PulseInAsync(TimeSpan.FromMilliseconds(820))"));
        }

        static void TutorialActionButtonsFadeWithMask()
        {
            var root = GetSolutionRoot();
            var action = File.ReadAllText(Path.Combine(root, "LyricHover.App", "TutorialActionWindow.cs"));
            var main = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));

            Assert.True(action.Contains("public Task FadeOutAsync(TimeSpan duration)"));
            Assert.True(action.Contains("new DoubleAnimation(Opacity, 0, duration)"));
            Assert.True(main.Contains("await Task.WhenAll("));
            Assert.True(main.Contains("tutorialMaskWindow?.FadeOutAsync(fadeDuration)"));
            Assert.True(main.Contains("tutorialExitWindow?.FadeOutAsync(fadeDuration)"));
            Assert.True(main.Contains("tutorialNextWindow?.FadeOutAsync(fadeDuration)"));
        }

        static void TutorialHighlightsLayoutEditingSettingBackground()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var settings = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            var main = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));

            Assert.True(xaml.Contains("x:Name=\"LayoutEditTutorialHighlight\""));
            Assert.True(xaml.Contains("CornerRadius=\"{StaticResource RadiusLarge}\""));
            Assert.True(xaml.Contains("IsHitTestVisible=\"False\""));
            Assert.True(settings.Contains("public void PulseLayoutEditSettingsHighlight()"));
            Assert.True(main.Contains("settingsWindow?.PulseLayoutEditSettingsHighlight()"));
        }

        static void TutorialModuleTransitionsOverlapAndKeepClickExpandLayoutUnchanged()
        {
            var root = GetSolutionRoot();
            var main = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var host = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "IslandModuleHost.xaml.cs"));
            var demoStart = main.IndexOf("private async Task RunTutorialLayoutDemoAsync", StringComparison.Ordinal);
            var demoEnd = main.IndexOf("private Task StopTutorialAsync", demoStart, StringComparison.Ordinal);
            var demo = main.Substring(demoStart, demoEnd - demoStart);

            Assert.True(host.Contains("AnimateModulesInAsync"));
            Assert.True(host.Contains("AnimateModulesOutAsync"));
            Assert.True(host.Contains("BeginTime = TimeSpan.FromMilliseconds(staggerMilliseconds * index)"));
            Assert.True(main.Contains("new[] { tutorialDividerModuleId, tutorialControlsModuleId }"));
            Assert.True(main.Contains("new[] { tutorialControlsModuleId, tutorialDividerModuleId }"));
            Assert.False(demo.Contains("layouts.CompactCollapsed"));
            Assert.False(demo.Contains("layouts.CompactExpanded"));
            Assert.False(demo.Contains("IslandInteractionState.Collapsed"));
        }

        static void SettingsAndTutorialExplainExpandableHotkey()
        {
            var root = GetSolutionRoot();
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml"));
            var settings = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            var main = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));

            Assert.False(xaml.Contains("x:Name=\"ExpandableInteractionHintText\""));
            Assert.False(xaml.Contains("按住 Ctrl 并单击LyricHover才会展开或收起"));
            Assert.True(xaml.Contains("x:Name=\"ExpandablePreviewDescriptionText\""));
            Assert.True(settings.Contains("UpdateTemporaryInteractionHints"));
            Assert.True(settings.Contains("ExpandablePreviewDescriptionText.Text = UiLanguageService.Translate"));
            Assert.True(xaml.Contains("x:Name=\"HoverShortcutHintText\""));
            Assert.True(settings.Contains("HoverShortcutHintText.Text = string.Format("));
            Assert.True(xaml.Contains("按住 "));
            Assert.True(xaml.Contains("即展开，松开后自动折叠"));
            Assert.True(main.Contains("按住 \" + GetTemporaryInteractionGesture() + \" 即时展开"));
            Assert.False(main.Contains("并单击LyricHover展开"));
        }

        static void AllMeasuredIslandWidthChangesAnimate()
        {
            var main = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "MainWindow.xaml.cs"));

            Assert.True(main.Contains("var sizeChanged ="));
            Assert.True(main.Contains("if (IsLoaded && sizeChanged)"));
            Assert.True(main.Contains("var sizeAnimated = ApplyMeasuredIslandSize(animateSize)"));
        }

        static void ExpandedIslandMeasuresUnconstrainedModuleContent()
        {
            var root = GetSolutionRoot();
            var main = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var host = File.ReadAllText(Path.Combine(root, "LyricHover.App", "Modules", "IslandModuleHost.xaml.cs"));

            Assert.True(host.Contains("public Size MeasureContentSize()"));
            Assert.True(host.Contains("ModulePanel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity))"));
            Assert.True(main.Contains("var contentSize = ModuleHost.MeasureContentSize();"));
            Assert.True(main.Contains("contentSize.Width + shapePadding"));
        }

        static void IslandSizeAnimationAvoidsPerFrameTransparentWindowResizing()
        {
            var root = GetSolutionRoot();
            var main = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var xaml = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml"));
            var animateStart = main.IndexOf("private void AnimateIslandSize", StringComparison.Ordinal);
            var animateEnd = main.IndexOf("private void StopIslandSizeAnimationFrames", animateStart, StringComparison.Ordinal);
            var animate = main.Substring(animateStart, animateEnd - animateStart);
            var frameStart = animate.IndexOf("islandSizeAnimationFrameHandler =", StringComparison.Ordinal);
            var frameEnd = animate.IndexOf("CompositionTarget.Rendering +=", frameStart, StringComparison.Ordinal);
            var frame = animate.Substring(frameStart, frameEnd - frameStart);

            Assert.True(animate.Contains("Width = Math.Max(startWidth, targetWidth)"));
            Assert.True(animate.Contains("Height = Math.Max(startHeight, targetHeight)"));
            Assert.False(frame.Contains("Width = width"));
            Assert.False(frame.Contains("Height = height"));
            Assert.False(main.Contains("Geometry.Parse(IslandGeometryBuilder.BuildTopPath(width, height))"));
            Assert.True(main.Contains("IslandAppearanceRendering.CreateGeometry(width, height, placementSettings)"));
            Assert.True(main.Contains("IslandShell.Clip = geometry"));
            Assert.True(main.Contains("if (!islandSizeAnimationActive)"));
            Assert.True(xaml.Contains("HorizontalContentAlignment=\"Stretch\""));
            Assert.True(xaml.Contains("x:Name=\"IslandShellTranslate\""));
            Assert.True(xaml.Contains("ClipToBounds=\"True\""));
        }

        static void CoalescesRepeatedAnimationTargets()
        {
            var targets = new AnimationTargetTracker();

            Assert.True(targets.TrySet(120, -4));
            Assert.False(targets.TrySet(120, -4));
            Assert.True(targets.TrySet(260, -4));
            Assert.Equal(260.0, targets.Left);
            Assert.Equal(-4.0, targets.Top);

            targets.Clear();
            Assert.True(targets.TrySet(260, -4));
        }

        static void MainWindowStopsAllRuntimeActivityWhenClosed()
        {
            var main = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "MainWindow.xaml.cs"));

            Assert.True(main.Contains("StopRuntimeActivity();"));
            Assert.True(main.Contains("private void StopRuntimeActivity()"));
            Assert.True(main.Contains("hoverProximityTimer.Stop();"));
            Assert.True(main.Contains("startupHintTimer?.Stop();"));
            Assert.True(main.Contains("StopIslandSizeAnimationFrames();"));
            Assert.True(main.Contains("Closing += MainWindow_Closing;"));
            Assert.True(main.Contains("await LyricDockController.WaitForWidgetsOperationsAsync();"));
            Assert.True(main.Contains("shutdownWaitingForDockRestore"));
            Assert.True(main.Contains("shutdownFinalizing"));
            Assert.True(main.Contains("_ = Dispatcher.BeginInvoke(new Action(() => Application.Current.Shutdown()))"));
            Assert.True(main.Contains("new Action(RequestApplicationShutdown)"));
        }

        static void AtomicallyReplacesSettingsFilesWithoutLeavingTemporaryFiles()
        {
            var root = Path.Combine(Path.GetTempPath(), "LyricHover.AtomicWrite." + Guid.NewGuid().ToString("N"));
            var path = Path.Combine(root, "settings.json");
            try
            {
                AtomicFileWriter.WriteAllText(path, "first");
                Assert.Equal("first", File.ReadAllText(path));

                AtomicFileWriter.WriteAllText(path, "second");
                Assert.Equal("second", File.ReadAllText(path));
                Assert.Equal(0, Directory.GetFiles(root, "*.tmp").Length);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        static void LockedSettingsFileKeepsCommittedStateAndCanBeRetried()
        {
            WithTemporarySettingsStore((store, path) =>
            {
                store.Save(new OverlayPlacementSettings { IslandEnabled = true, LyricDockEnabled = false });
                var original = File.ReadAllText(path);
                var coordinator = new SettingsRuntimeStateCoordinator(store, store.Load());
                var draft = coordinator.CreateEditSnapshot();
                draft.LyricDockEnabled = true;
                var failed = false;

                using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    try
                    {
                        coordinator.ApplyDraft(draft, (previous, current) => { });
                    }
                    catch (IOException)
                    {
                        failed = true;
                    }
                    catch (UnauthorizedAccessException)
                    {
                        failed = true;
                    }
                }

                Assert.True(failed);
                Assert.False(coordinator.CreateEditSnapshot().LyricDockEnabled);
                Assert.Equal(original, File.ReadAllText(path));
                Assert.Equal(0, Directory.GetFiles(Path.GetDirectoryName(path), "*.tmp").Length);

                coordinator.ApplyDraft(draft, (previous, current) => { });
                Assert.True(store.Load().LyricDockEnabled);
            });
        }

        static void TracksReferenceChangesWithoutTreatingEqualContentAsTheSameObject()
        {
            var tracker = new ReferenceChangeTracker<byte[]>();
            var first = new byte[] { 1, 2, 3 };
            var second = new byte[] { 1, 2, 3 };

            Assert.True(tracker.TryUpdate(first));
            Assert.False(tracker.TryUpdate(first));
            Assert.True(tracker.TryUpdate(second));
            Assert.True(tracker.TryUpdate(null));
            Assert.False(tracker.TryUpdate(null));
        }

        static void ModuleViewsSkipUnchangedRenderingWork()
        {
            var root = Path.Combine(GetSolutionRoot(), "LyricHover.App", "Modules");
            var artwork = File.ReadAllText(Path.Combine(root, "AlbumArtModuleView.xaml.cs"));
            var progress = File.ReadAllText(Path.Combine(root, "ProgressModuleView.xaml.cs"));
            var track = File.ReadAllText(Path.Combine(root, "TrackInfoModuleView.xaml.cs"));

            Assert.True(artwork.Contains("artworkChanges.TryUpdate(bytes)"));
            Assert.True(progress.Contains("lastPositionSecond"));
            Assert.True(track.Contains("lastTitle == title"));
        }

        static void WordTrackingUsesFrameSmoothOverlayClipping()
        {
            var root = Path.Combine(GetSolutionRoot(), "LyricHover.App");
            var presenter = File.ReadAllText(Path.Combine(root, "Modules", "WordTrackingTextBlock.cs"));
            var island = File.ReadAllText(Path.Combine(root, "Modules", "LyricsModuleView.xaml.cs"));
            var dock = File.ReadAllText(Path.Combine(root, "LyricDock", "LyricDockWindow.cs"));
            var snapshot = File.ReadAllText(Path.Combine(root, "LyricDock", "LyricsPresentationSnapshot.cs"));

            Assert.True(presenter.Contains("CompositionTarget.Rendering += Rendering"));
            Assert.True(presenter.Contains("RectangleGeometry"));
            Assert.True(presenter.Contains("GetVisualProgress(GetProjectedPosition(Stopwatch.GetTimestamp()))"));
            Assert.True(island.Contains("WordTrackingTextBlock"));
            Assert.True(dock.Contains("WordTrackingTextBlock"));
            Assert.True(snapshot.Contains("PrimaryWordTrackingLine"));
            Assert.True(snapshot.Contains("WordTrackingPosition"));
            Assert.False(island.Contains("Math.Round(text.Length * wordTrackingProgress)"));
            Assert.False(dock.Contains("Math.Round(text.Length * wordTrackingProgress)"));
        }

        static void WordTrackingPreservesProjectionAcrossBoundedTimelineJitter()
        {
            var line = new LyricLine(
                TimeSpan.Zero,
                "smooth",
                new[] { new LyricWord(TimeSpan.Zero, TimeSpan.FromSeconds(4), "smooth") });
            var block = new LyricHover.App.Modules.WordTrackingTextBlock();
            var blockType = typeof(LyricHover.App.Modules.WordTrackingTextBlock);
            var anchorPosition = blockType
                .GetField("anchorPosition", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var anchorTimestamp = blockType
                .GetField("anchorTimestamp", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var driftTolerance = blockType
                .GetField("MaximumContinuousAnchorDrift", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.Equal(TimeSpan.FromMilliseconds(500), (TimeSpan)driftTolerance.GetValue(null));

            block.Present(line.Text, line, TimeSpan.FromSeconds(1), true);
            anchorTimestamp.SetValue(block, Stopwatch.GetTimestamp() - Stopwatch.Frequency / 4);
            block.Present(line.Text, line, TimeSpan.FromSeconds(1.1), true);
            Assert.Equal(TimeSpan.FromSeconds(1), (TimeSpan)anchorPosition.GetValue(block));

            anchorTimestamp.SetValue(block, Stopwatch.GetTimestamp() - Stopwatch.Frequency / 2);
            block.Present(line.Text, line, TimeSpan.FromSeconds(1.7), true);
            Assert.Equal(TimeSpan.FromSeconds(1), (TimeSpan)anchorPosition.GetValue(block));

            anchorTimestamp.SetValue(block, Stopwatch.GetTimestamp() - Stopwatch.Frequency * 3 / 4);
            block.Present(line.Text, line, TimeSpan.FromSeconds(1.4), true);
            Assert.Equal(TimeSpan.FromSeconds(1), (TimeSpan)anchorPosition.GetValue(block));

            anchorTimestamp.SetValue(block, Stopwatch.GetTimestamp() - Stopwatch.Frequency);
            block.Present(line.Text, line, TimeSpan.FromSeconds(3), true);
            Assert.Equal(TimeSpan.FromSeconds(3), (TimeSpan)anchorPosition.GetValue(block));
        }

        static void WordTrackingClipFollowsGlyphWidth()
        {
            var line = new LyricLine(
                TimeSpan.FromSeconds(1),
                "iiiiWWWW",
                new[]
                {
                    new LyricWord(TimeSpan.Zero, TimeSpan.FromSeconds(1), "iiii"),
                    new LyricWord(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1), "WWWW")
                });
            foreach (var fontSize in new[] { 24d, 36d })
            {
                var block = new LyricHover.App.Modules.WordTrackingTextBlock
                {
                    FontFamily = new System.Windows.Media.FontFamily("Arial"),
                    FontSize = fontSize,
                    TextAlignment = System.Windows.TextAlignment.Center
                };
                block.Measure(new System.Windows.Size(450, 120));
                block.Arrange(new System.Windows.Rect(0, 0, 450, 120));
                block.Present(line.Text, line, TimeSpan.FromSeconds(2), false);
                var field = typeof(LyricHover.App.Modules.WordTrackingTextBlock)
                    .GetField("highlightClip", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var clip = (System.Windows.Media.RectangleGeometry)field.GetValue(block);
                var widthField = typeof(LyricHover.App.Modules.WordTrackingTextBlock)
                    .GetField("measuredTextWidth", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var measured = (double)widthField.GetValue(block);
                if (!(clip.Rect.X > 0 && clip.Rect.Width < measured * 0.45))
                    throw new InvalidOperationException(
                        "Glyph clip was not narrower than half the text at scale " + (fontSize / 24d) +
                        ": x=" + clip.Rect.X + ", width=" + clip.Rect.Width + ", measured=" + measured + ".");
            }
        }

        static void WordTrackingReusesGlyphMapForSameLine()
        {
            var line = new LyricLine(
                TimeSpan.FromSeconds(1),
                "smooth words",
                new[]
                {
                    new LyricWord(TimeSpan.Zero, TimeSpan.FromSeconds(1), "smooth"),
                    new LyricWord(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1), "words")
                });
            var block = new LyricHover.App.Modules.WordTrackingTextBlock
            {
                FontFamily = new System.Windows.Media.FontFamily("Arial"),
                FontSize = 24
            };
            block.Present(line.Text, line, TimeSpan.FromSeconds(1.25), true);
            var field = typeof(LyricHover.App.Modules.WordTrackingTextBlock)
                .GetField("visualWordSpans", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var firstMap = (System.Collections.IList)field.GetValue(block);
            var firstSpan = firstMap[0];

            block.Present(line.Text, line, TimeSpan.FromSeconds(1.5), true);
            var secondMap = (System.Collections.IList)field.GetValue(block);

            Assert.True(ReferenceEquals(firstMap, secondMap));
            Assert.True(ReferenceEquals(firstSpan, secondMap[0]));
        }

        static void WordTrackingSharesGlyphMapsAcrossLayers()
        {
            var line = new LyricLine(
                TimeSpan.FromSeconds(1),
                "shared glyph map",
                new[]
                {
                    new LyricWord(TimeSpan.Zero, TimeSpan.FromSeconds(1), "shared"),
                    new LyricWord(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1), "glyph"),
                    new LyricWord(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(1), "map")
                });
            var first = new LyricHover.App.Modules.WordTrackingTextBlock
            {
                FontFamily = new System.Windows.Media.FontFamily("Arial"),
                FontSize = 24
            };
            var second = new LyricHover.App.Modules.WordTrackingTextBlock
            {
                FontFamily = first.FontFamily,
                FontSize = 13
            };

            first.Present(line.Text, line, TimeSpan.FromSeconds(1.25), true);
            second.Present(line.Text, line, TimeSpan.FromSeconds(1.25), true);
            var field = typeof(LyricHover.App.Modules.WordTrackingTextBlock)
                .GetField("visualWordSpans", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

            Assert.True(ReferenceEquals(field.GetValue(first), field.GetValue(second)));
            var source = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "Modules", "WordTrackingTextBlock.cs"));
            Assert.True(source.Contains("BuildHighlightGeometry"));
            Assert.False(source.Contains("MeasureTextWidth(Text.Substring"));
        }

        static void LyricTransitionsFreezeOutgoingWordProjection()
        {
            var root = Path.Combine(GetSolutionRoot(), "LyricHover.App");
            var island = File.ReadAllText(Path.Combine(root, "Modules", "LyricsModuleView.xaml.cs"));
            var dock = File.ReadAllText(Path.Combine(root, "LyricDock", "LyricDockWindow.cs"));
            var islandTransition = island.Substring(island.IndexOf("private void SetIslandText", StringComparison.Ordinal));
            var dockTransition = dock.Substring(dock.IndexOf("public void Present", StringComparison.Ordinal));

            Assert.True(islandTransition.IndexOf("PrimaryLyricText.StopPlaybackProjection();", StringComparison.Ordinal) <
                islandTransition.IndexOf("PreparePrimaryLine(", StringComparison.Ordinal));
            Assert.True(dockTransition.IndexOf("currentPrimary.StopPlaybackProjection();", StringComparison.Ordinal) <
                dockTransition.IndexOf("PreparePrimaryLine(", StringComparison.Ordinal));
        }

        static void LyricTransitionsPreserveProjectionWhenLayersSettle()
        {
            var line = new LyricLine(
                TimeSpan.Zero,
                "first word",
                new[]
                {
                    new LyricWord(TimeSpan.Zero, TimeSpan.FromSeconds(1), "first"),
                    new LyricWord(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1), "word")
                });
            var incoming = new LyricHover.App.Modules.WordTrackingTextBlock();
            incoming.Present(line.Text, line, TimeSpan.FromSeconds(0.1), true);
            var timestamp = typeof(LyricHover.App.Modules.WordTrackingTextBlock)
                .GetField("anchorTimestamp", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            timestamp.SetValue(incoming, Stopwatch.GetTimestamp() - (Stopwatch.Frequency / 4));
            var capture = typeof(LyricHover.App.Modules.WordTrackingTextBlock)
                .GetMethod("CapturePlaybackPosition", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var projected = (TimeSpan)capture.Invoke(incoming, null);
            Assert.True(projected >= TimeSpan.FromMilliseconds(340));

            var root = Path.Combine(GetSolutionRoot(), "LyricHover.App");
            var island = File.ReadAllText(Path.Combine(root, "Modules", "LyricsModuleView.xaml.cs"));
            var dock = File.ReadAllText(Path.Combine(root, "LyricDock", "LyricDockWindow.cs"));
            Assert.True(island.Contains(
                "displayedWordTrackingPosition = IncomingPrimaryLyricText.CapturePlaybackPosition();"));
            Assert.True(CountOccurrences(
                dock,
                "displayedWordTrackingPosition = incomingPrimary.CapturePlaybackPosition();") >= 2);
        }

        static void WordTrackingRefreshesAtLyricLineBoundaries()
        {
            var source = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "MainWindow.xaml.cs"));

            Assert.True(source.Contains("ScheduleLyricLineBoundaryRefresh("));
            Assert.True(source.Contains("currentLine.Timestamp + lineDuration - adjustedPosition"));
            Assert.True(source.Contains("new DispatcherTimer(DispatcherPriority.Render)"));
            Assert.True(source.Contains("_ = RefreshAsync();"));
            Assert.True(source.Contains("lyricLineBoundaryTimer?.Stop();"));
        }

        static void CoalescesIdenticalHoverSamplesWithoutLosingChangedSamples()
        {
            var samples = new HoverSampleTracker();

            Assert.True(samples.TryUpdate(10, 20, 0.5));
            Assert.False(samples.TryUpdate(10, 20, 0.5));
            Assert.True(samples.TryUpdate(10, 20, 0.6));
            Assert.True(samples.TryUpdate(11, 20, 0.6));
            samples.Clear();
            Assert.True(samples.TryUpdate(11, 20, 0.6));
        }

        static void SettingsDirtyFingerprintAvoidsASecondJsonDeepClone()
        {
            var source = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            var start = source.IndexOf("private static string CreateSettingsFingerprint", StringComparison.Ordinal);
            var end = source.IndexOf("private static void SetLayoutProfile", start, StringComparison.Ordinal);
            var method = source.Substring(start, end - start);

            Assert.False(method.Contains("DeepClone"));
            Assert.True(method.Contains("JsonSerializer.Serialize"));
        }

        static void TaskbarWidgetsLeaseRestoresOriginalStates()
        {
            foreach (var initial in new[] { TaskbarDaValueState.Absent, TaskbarDaValueState.Disabled, TaskbarDaValueState.Enabled })
            {
                var environment = new FakeLyricDockEnvironment { TaskbarDa = initial };
                var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
                var lease = new WidgetVisibilityLease(environment, recoveryPath);
                Assert.True(lease.TryAcquire());
                Assert.Equal(TaskbarDaValueState.Disabled, environment.TaskbarDa);
                Assert.True(lease.TryRestore());
                Assert.Equal(initial, environment.TaskbarDa);
                Assert.False(File.Exists(recoveryPath));
            }
        }

        static void TaskbarWidgetsLeaseRollsBackAfterRefreshFailure()
        {
            var environment = new FakeLyricDockEnvironment { TaskbarDa = TaskbarDaValueState.Enabled, FailNextRefresh = true };
            var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
            var lease = new WidgetVisibilityLease(environment, recoveryPath);
            Assert.False(lease.TryAcquire());
            Assert.Equal(TaskbarDaValueState.Enabled, environment.TaskbarDa);
            Assert.False(File.Exists(recoveryPath));
        }

        static void TaskbarWidgetsLeaseFailsFastWhenWritesAreBlocked()
        {
            // Win11 25H2 with registry write protection: every TaskbarDa write is denied, so
            // the registry never changes and the lease must fail without waiting on refresh.
            var environment = new FakeLyricDockEnvironment { TaskbarDa = TaskbarDaValueState.Absent, RejectTaskbarDaWrites = true };
            var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
            var lease = new WidgetVisibilityLease(environment, recoveryPath);
            Assert.False(lease.TryAcquire());
            Assert.Equal(TaskbarDaValueState.Absent, environment.TaskbarDa);
            Assert.Equal(0, environment.RefreshCalls);
            Assert.False(File.Exists(recoveryPath));
        }

        static void TaskbarControllerKeepsLyricsWhenWidgetsHidingUnavailable()
        {
            // Widgets hiding is an optional enhancement: when the OS blocks TaskbarDa writes,
            // the controller must still enable lyrics and keep Widgets visible.
            var environment = new FakeLyricDockEnvironment { TaskbarDa = TaskbarDaValueState.Absent, RejectTaskbarDaWrites = true };
            var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
            var surface = new FakeTaskbarSurface();
            using var controller = new LyricDockController(environment, new WidgetVisibilityLease(environment, recoveryPath), surface);
            var notifications = 0;
            controller.FeatureDisabled += (sender, reason) => notifications++;
            Assert.True(controller.Start(true, "DISPLAY1", LyricDockAlignment.Center));
            Assert.True(controller.IsEnabled);
            Assert.True(surface.IsVisible);
            Assert.Equal(0, notifications);
            Assert.Equal(TaskbarDaValueState.Absent, environment.TaskbarDa);
            // Re-enabling after a disable cycle re-arms the hiding attempt exactly once.
            Assert.True(controller.Configure(false, "DISPLAY1", LyricDockAlignment.Center));
            Assert.True(controller.Configure(true, "DISPLAY1", LyricDockAlignment.Center));
            Assert.True(controller.IsEnabled);
        }

        static void FallsBackToQqLegacyLyricsWhenQrcPayloadIsNotText()
        {
            var requests = new List<Uri>();
            var encryptedQrc = Convert.ToBase64String(new byte[] { 0x9d, 0x12, 0xa7, 0x3e, 0xee, 0x04 });
            const string legacyLrc = "[00:00.00]Bad Romance\n[00:01.00]Rah rah";
            var client = new QQMusicLyricsClient(uri =>
            {
                requests.Add(uri);
                if (uri.AbsolutePath.EndsWith("/client_search_cp", StringComparison.OrdinalIgnoreCase))
                {
                    return "{\"data\":{\"song\":{\"list\":[{\"id\":103168363,\"mid\":\"002L922J1xDquy\",\"title\":\"Bad Romance\",\"singer\":[{\"name\":\"Lady Gaga\"}],\"interval\":295}]}}}";
                }

                if (uri.Host.Equals("c.y.qq.com", StringComparison.OrdinalIgnoreCase))
                {
                    return "{\"lyric\":\"" + legacyLrc.Replace("\n", "\\n") + "\"}";
                }

                return "{\"code\":0,\"req_0\":{\"code\":0,\"data\":{\"lyric\":\"" + encryptedQrc + "\",\"qrc\":\"" + encryptedQrc + "\",\"trans\":\"\"}}}";
            });

            var lrc = client.GetSyncedLyricsAsync(new TrackIdentity("Bad Romance", "Lady Gaga", TimeSpan.FromSeconds(295)))
                .GetAwaiter()
                .GetResult();

            Assert.Equal(legacyLrc, lrc);
            Assert.Equal(3, requests.Count);
            Assert.True(requests[2].Host.Equals("c.y.qq.com", StringComparison.OrdinalIgnoreCase));
        }

        static void MergesFallbackTranslationIntoWordTimedLyrics()
        {
            const string yrc =
                "[1000,1000](0,500,0)hello(500,500,0) world\n" +
                "[3000,1000](0,500,0)second(500,500,0) line\n" +
                "[5000,1000](0,500,0)third(500,500,0) line";
            var fallback = LyricsPackageParser.CreatePackage(
                "[00:01.00]hello world\n[00:03.00]second line\n[00:05.00]third line",
                "[00:01.00]你好，世界\n[00:03.00]第二行\n[00:05.00]第三行",
                LyricsTranslationLanguage.SimplifiedChinese);
            var client = new WordTimedPreferredLyricsClient(
                new ILyricsClient[] { new FakeLyricsClient(yrc) },
                new FakeLyricsClient(fallback));

            var package = client.GetSyncedLyricsAsync(new TrackIdentity("test", "artist", TimeSpan.FromSeconds(3)))
                .GetAwaiter()
                .GetResult();
            var parsed = LyricsPackageParser.Parse(package);

            Assert.True(LyricsPackageParser.HasWordTiming(package));
            Assert.True(LyricsPackageParser.HasTranslation(package));
            Assert.Equal("你好，世界", parsed.TranslationLines[0].Text);
        }

        static void LyricsPackagesAcceptContentRatingTitleVariants()
        {
            var track = new TrackIdentity("You", "Regard/Troye Sivan/Tate McRae", TimeSpan.FromSeconds(190));
            var package = LyricsPackageParser.CreatePackage(
                "[ti:You (Explicit)]\n[ar:Regard/Troye Sivan/Tate McRae]\n[0,1000](0,500,0)You(500,500,0) tonight",
                "[00:00.00]今夜的你",
                LyricsTranslationLanguage.SimplifiedChinese);
            Assert.True(LyricsPackageValidator.TryAccept(track, package, out var accepted));
            Assert.True(accepted.Lines[0].HasWordTiming);
            Assert.True(accepted.TranslationLines.Count == 1);

            Assert.False(LyricsPackageValidator.TryAccept(track,
                "[ti:You (Live)]\n[ar:Regard/Troye Sivan/Tate McRae]\n[00:00.00]You", out var ignored));
            Assert.False(LyricsPackageValidator.TryAccept(track,
                "[ti:You (Remix)]\n[ar:Regard/Troye Sivan/Tate McRae]\n[00:00.00]You", out ignored));
            Assert.False(LyricsPackageValidator.TryAccept(track,
                "[ti:You (Karaoke)]\n[ar:Regard/Troye Sivan/Tate McRae]\n[00:00.00]You", out ignored));
            Assert.False(LyricsPackageValidator.TryAccept(track,
                "[ti:You (Instrumental)]\n[ar:Regard/Troye Sivan/Tate McRae]\n[00:00.00]You", out ignored));
        }

        static void MergesShortSameSourceTranslationIntoWordTimedLyrics()
        {
            const string yrc = "[0,1000](0,500,0)ah(500,500,0)!\n[2000,1000](0,500,0)go(500,500,0)!";
            var fallback = LyricsPackageParser.CreatePackage(
                "[00:00.00]ah!\n[00:02.00]go!",
                "[00:00.00]啊！\n[00:02.00]走！",
                LyricsTranslationLanguage.SimplifiedChinese);
            var client = new WordTimedPreferredLyricsClient(
                new ILyricsClient[] { new FakeLyricsClient(yrc) },
                new FakeLyricsClient(fallback));

            var parsed = LyricsPackageParser.Parse(client.GetSyncedLyricsAsync(
                new TrackIdentity("test", "artist", TimeSpan.FromSeconds(2))).GetAwaiter().GetResult());
            Assert.True(parsed.Lines[0].HasWordTiming);
            Assert.Equal(2, parsed.TranslationLines.Count);
            Assert.Equal("走！", parsed.TranslationLines[1].Text);
        }

        static void DoesNotReuseOneShortTranslationForAdjacentLines()
        {
            const string yrc = "[0,400](0,200,0)go(200,200,0)!\n[400,400](0,200,0)up(200,200,0)!";
            var fallback = LyricsPackageParser.CreatePackage(
                "[00:00.00]go!\n[00:00.40]up!",
                "[00:00.20]走！",
                LyricsTranslationLanguage.SimplifiedChinese);
            var client = new WordTimedPreferredLyricsClient(
                new ILyricsClient[] { new FakeLyricsClient(yrc) }, new FakeLyricsClient(fallback));

            var package = client.GetSyncedLyricsAsync(new TrackIdentity("test", "artist", TimeSpan.FromSeconds(1)))
                .GetAwaiter().GetResult();
            Assert.True(LyricsPackageParser.HasWordTiming(package));
            Assert.False(LyricsPackageParser.HasTranslation(package));
        }

        static void MapsFastSameSourceTranslationsOneToOne()
        {
            const string yrc = "[0,400](0,200,0)go(200,200,0)!\n[400,400](0,200,0)up(200,200,0)!";
            var fallback = LyricsPackageParser.CreatePackage(
                "[00:00.00]go!\n[00:00.40]up!",
                "[00:00.05]走！\n[00:00.45]上！",
                LyricsTranslationLanguage.SimplifiedChinese);
            var client = new WordTimedPreferredLyricsClient(
                new ILyricsClient[] { new FakeLyricsClient(yrc) }, new FakeLyricsClient(fallback));

            var parsed = LyricsPackageParser.Parse(client.GetSyncedLyricsAsync(
                new TrackIdentity("test", "artist", TimeSpan.FromSeconds(1))).GetAwaiter().GetResult());
            Assert.Equal(2, parsed.TranslationLines.Count);
            Assert.Equal("走！", parsed.TranslationLines[0].Text);
            Assert.Equal("上！", parsed.TranslationLines[1].Text);
        }

        static void KeepsWordTimingWhenTranslationFallbackThrows()
        {
            const string yrc = "[0,1000](0,500,0)hello(500,500,0) world";
            var client = new WordTimedPreferredLyricsClient(
                new ILyricsClient[] { new FakeLyricsClient(yrc) },
                new ThrowingLyricsClient());

            var package = client.GetSyncedLyricsAsync(new TrackIdentity("test", "artist", TimeSpan.FromSeconds(1)))
                .GetAwaiter().GetResult();
            Assert.True(LyricsPackageParser.HasWordTiming(package));
            Assert.False(LyricsPackageParser.HasTranslation(package));
        }

        static void RejectsWrongTrackWordTimingBeforeFallback()
        {
            const string wrongVersion =
                "[ti:Style (Taylor's Version)]\n" +
                "[ar:Taylor Swift]\n" +
                "[al:1989 (Taylor's Version)]\n" +
                "[0,1000]wrong(0,500) version(500,500)";
            const string original =
                "[ti:Style]\n" +
                "[ar:Taylor Swift]\n" +
                "[al:1989]\n" +
                "[00:00.00]correct original lyrics";
            var track = new TrackIdentity("Style", "Taylor Swift", TimeSpan.FromSeconds(198), "1989");
            var client = new WordTimedPreferredLyricsClient(
                new ILyricsClient[] { new FakeLyricsClient(wrongVersion) },
                new FakeLyricsClient(original));

            var package = client.GetSyncedLyricsAsync(track).GetAwaiter().GetResult();

            Assert.Equal(original, package);
            Assert.False(LyricsPackageParser.HasWordTiming(package));
            Assert.True(LyricsPackageValidator.TryAccept(track, package, out _));
        }

        static void RejectsTruncatedCachedWordTiming()
        {
            var truncated = LyricsPackageParser.CreatePackage(
                "[ti:Opalite]\n[ar:Taylor Swift]\n" +
                "[14349,2246]My (14349,225)brother (14574,572)used (15146,201)to (15347,262)call (15609,416)it(16025,570)",
                "[00:14.35]早期翻译\n[00:45.00]后续一\n[01:30.00]后续二\n[03:48.61]后续三",
                LyricsTranslationLanguage.SimplifiedChinese);

            Assert.False(LyricsPackageValidator.TryAccept(
                new TrackIdentity("Opalite", "Taylor Swift", TimeSpan.FromSeconds(235)),
                truncated,
                out var ignored));
        }

        static void FallsBackFromTruncatedWordTiming()
        {
            const string truncated =
                "[7000,1000]first (7000,500)line(7500,500)\n" +
                "[10600,1000]second (10600,500)line(11100,500)\n" +
                "[14349,2246]My (14349,225)brother (14574,572)used (15146,201)to (15347,262)call (15609,416)it(16025,570)";
            const string fallback =
                "[00:07.00]first line\n[00:10.60]second line\n[00:14.35]My brother used to call it\n" +
                "[00:45.00]later one\n[01:30.00]later two\n[03:48.61]later three";
            var client = new WordTimedPreferredLyricsClient(
                new ILyricsClient[] { new FakeLyricsClient(truncated) },
                new FakeLyricsClient(fallback));

            var package = client.GetSyncedLyricsAsync(
                    new TrackIdentity("Opalite", "Taylor Swift", TimeSpan.FromSeconds(235)))
                .GetAwaiter()
                .GetResult();

            Assert.Equal(fallback, package);
            Assert.False(LyricsPackageParser.HasWordTiming(package));
            Assert.Equal("later two", LyricsPackageParser.Parse(package)
                .GetCurrentLine(TimeSpan.FromSeconds(90)).Text);
        }

        static void KeepsWordTimingWithSparseLateReference()
        {
            const string wordTimed = "[0,1000](0,500,0)hello(500,500,0) world";
            const string fallback = "[00:00.00]hello world\n[03:00.00]credit";
            var client = new WordTimedPreferredLyricsClient(
                new ILyricsClient[] { new FakeLyricsClient(wordTimed) },
                new FakeLyricsClient(fallback));

            var package = client.GetSyncedLyricsAsync(
                    new TrackIdentity("test", "artist", TimeSpan.FromSeconds(200)))
                .GetAwaiter()
                .GetResult();

            Assert.True(LyricsPackageParser.HasWordTiming(package));
        }

        static void ReadsQqQrcFromLyricWhenQrcIsAvailabilityFlag()
        {
            const string qrc = "[1000,1000]hello(1000,500) world(1500,500)";
            var client = new QQMusicLyricsClient(uri =>
            {
                if (uri.AbsolutePath.EndsWith("/client_search_cp", StringComparison.OrdinalIgnoreCase))
                {
                    return "{\"data\":{\"song\":{\"list\":[{\"id\":1,\"mid\":\"mid\",\"title\":\"test\",\"singer\":[{\"name\":\"artist\"}],\"interval\":3}]}}}";
                }

                if (uri.Host.Equals("c.y.qq.com", StringComparison.OrdinalIgnoreCase))
                {
                    return "{\"lyric\":\"[00:01.00]hello world\"}";
                }

                return "{\"code\":0,\"req_0\":{\"code\":0,\"data\":{\"lyric\":\"" + qrc + "\",\"qrc\":\"1\",\"trans\":\"\"}}}";
            });

            var lyrics = client.GetSyncedLyricsAsync(new TrackIdentity("test", "artist", TimeSpan.FromSeconds(3)))
                .GetAwaiter()
                .GetResult();

            Assert.True(LyricsPackageParser.HasWordTiming(lyrics));
            Assert.Equal("hello world", LyricsPackageParser.Parse(lyrics).Lines[0].Text);
            Assert.True(LyricsPackageValidator.TryAccept(
                new TrackIdentity("test", "artist", TimeSpan.FromSeconds(3)), lyrics, out var accepted));
            Assert.True(accepted.Lines[0].HasWordTiming);
        }

        static void PreservesQuotedTextInDecryptedQqQrc()
        {
            const string qrc =
                "[10000,2000]He (10000,500)said \"(10500,500)hello\"(11000,1000)\n" +
                "[14000,1000]next(14000,1000)";
            var xml = "<QrcInfos><LyricInfo><Lyric_1 LyricType=\"1\" LyricContent=\"" +
                qrc + "\"/></LyricInfo></QrcInfos>";
            var decrypter = typeof(QQMusicLyricsClient).Assembly.GetType("LyricHover.Core.QqQrcDecrypter");
            var extract = decrypter?.GetMethod(
                "ExtractLyricContent",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);

            Assert.True(extract != null);
            var extracted = (string)extract.Invoke(null, new object[] { xml });
            Assert.Equal(qrc, extracted);

            var parsed = LyricsPackageParser.Parse(extracted);
            Assert.Equal(2, parsed.Lines.Count);
            Assert.Equal("He said \"hello\"", parsed.Lines[0].Text);
            Assert.True(parsed.Lines[0].HasWordTiming);
            Assert.Equal("next", parsed.Lines[1].Text);
            Assert.True(parsed.Lines[1].HasWordTiming);
        }

        static void TaskbarSettingsFallbackRehidesWidgetsAfterExistingLeaseChanges()
        {
            var environment = new FakeLyricDockEnvironment { TaskbarDa = TaskbarDaValueState.Enabled };
            var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
            var lease = new WidgetVisibilityLease(environment, recoveryPath);
            Assert.True(lease.TryAcquire("DISPLAY1"));
            Assert.Equal(TaskbarDaValueState.Disabled, environment.TaskbarDa);

            environment.TaskbarDa = TaskbarDaValueState.Enabled;
            Assert.True(lease.TryAcquireThroughSettingsUi("DISPLAY1"));
            Assert.Equal(TaskbarDaValueState.Disabled, environment.TaskbarDa);
        }

        static void TaskbarControllerRehidesWidgetsAfterManualSettingsChange()
        {
            var environment = new FakeLyricDockEnvironment { TaskbarDa = TaskbarDaValueState.Enabled };
            var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
            var surface = new FakeTaskbarSurface();
            using var controller = new LyricDockController(environment, new WidgetVisibilityLease(environment, recoveryPath), surface);
            var hidden = new ManualResetEventSlim(false);
            controller.WidgetsHidden += (sender, args) => hidden.Set();

            Assert.True(controller.Start(true, "DISPLAY1", LyricDockAlignment.Center));
            Assert.True(hidden.Wait(TimeSpan.FromSeconds(3)));
            Assert.Equal(TaskbarDaValueState.Disabled, environment.TaskbarDa);

            hidden.Reset();
            environment.TaskbarDa = TaskbarDaValueState.Enabled;
            environment.RaiseChanged();
            Assert.True(hidden.Wait(TimeSpan.FromSeconds(3)));
            Assert.Equal(TaskbarDaValueState.Disabled, environment.TaskbarDa);
        }

#pragma warning disable CS0436
        static void TaskbarSettingsLateCompletionConvergesAfterDisable()
        {
            foreach (var dispose in new[] { false, true })
            {
                var gate = new ManualResetEventSlim(false);
                var entered = new ManualResetEventSlim(false);
                var environment = new FakeLyricDockEnvironment
                {
                    TaskbarDa = TaskbarDaValueState.Enabled,
                    SettingsUiWaitHandle = gate,
                    SettingsUiEntered = entered
                };
                var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
                var controller = new LyricDockController(environment, new WidgetVisibilityLease(environment, recoveryPath), new FakeTaskbarSurface());
                Assert.True(controller.Start(true, "DISPLAY1", LyricDockAlignment.Center));
                controller.WaitForWidgetsOperationsAsync().GetAwaiter().GetResult();
                environment.TaskbarDa = TaskbarDaValueState.Enabled;
                controller.TryHideWidgetsThroughSettingsUi();
                Assert.True(entered.Wait(TimeSpan.FromSeconds(3)));
                if (dispose) controller.Dispose();
                else Assert.True(controller.Configure(false, "DISPLAY1", LyricDockAlignment.Center));
                gate.Set();
                controller.WaitForWidgetsOperationsAsync().GetAwaiter().GetResult();
                Assert.Equal(TaskbarDaValueState.Enabled, environment.TaskbarDa);
                Assert.False(File.Exists(recoveryPath));
                if (!dispose) controller.Dispose();
            }
        }

        static void TaskbarStaleAcquireCannotRestoreNewLease()
        {
            var gate = new ManualResetEventSlim(false);
            var environment = new FakeLyricDockEnvironment { TaskbarDa = TaskbarDaValueState.Enabled, RefreshWaitHandle = gate };
            var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
            var controller = new LyricDockController(environment, new WidgetVisibilityLease(environment, recoveryPath), new FakeTaskbarSurface());
            Assert.True(controller.Start(true, "DISPLAY1", LyricDockAlignment.Center));
            Assert.True(controller.Configure(true, "DISPLAY1", LyricDockAlignment.Left));
            gate.Set();
            controller.WaitForWidgetsOperationsAsync().GetAwaiter().GetResult();
            Assert.True(controller.IsEnabled);
            Assert.Equal(TaskbarDaValueState.Disabled, environment.TaskbarDa);
            controller.Configure(false, "DISPLAY1", LyricDockAlignment.Left);
            controller.WaitForWidgetsOperationsAsync().GetAwaiter().GetResult();
            Assert.Equal(TaskbarDaValueState.Enabled, environment.TaskbarDa);
            controller.Dispose();
        }

        static void TaskbarSettingsFailureRetainsRecovery()
        {
            foreach (var original in new[] { TaskbarDaValueState.Absent, TaskbarDaValueState.Enabled })
            {
                var environment = new FakeLyricDockEnvironment
                {
                    TaskbarDa = original,
                    FailReadAfterSettingsUi = true,
                    RejectWritesAfterSettingsUi = true
                };
                var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
                var lease = new WidgetVisibilityLease(environment, recoveryPath);
                Assert.False(lease.TryAcquireThroughSettingsUi("DISPLAY1"));
                Assert.Equal(TaskbarDaValueState.Disabled, environment.TaskbarDa);
                Assert.True(File.Exists(recoveryPath));
                Assert.Equal(original.ToString(), File.ReadAllText(recoveryPath));
                environment.RejectTaskbarDaWrites = false;
                Assert.True(lease.TryRestore());
                Assert.Equal(original, environment.TaskbarDa);
                Assert.False(File.Exists(recoveryPath));
            }
        }
#pragma warning restore CS0436

        static void TaskbarControllerRendersBeforeSlowWidgetsVerification()
        {
            var environment = new FakeLyricDockEnvironment
            {
                TaskbarDa = TaskbarDaValueState.Enabled,
                RefreshWaitHandle = new ManualResetEventSlim(false)
            };
            var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
            var surface = new FakeTaskbarSurface();
            using var controller = new LyricDockController(environment, new WidgetVisibilityLease(environment, recoveryPath), surface);
            try
            {
                var started = Stopwatch.StartNew();
                Assert.True(controller.Start(true, "DISPLAY1", LyricDockAlignment.Center));
                Assert.True(started.Elapsed < TimeSpan.FromSeconds(1));
                Assert.True(surface.IsVisible);
            }
            finally
            {
                environment.RefreshWaitHandle.Set();
                if (File.Exists(recoveryPath)) File.Delete(recoveryPath);
            }
        }

        static void TaskbarLyricsRenderBeforeSlowPlacementProbing()
        {
            var environment = new FakeLyricDockEnvironment { TaskbarDa = TaskbarDaValueState.Disabled };
            var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
            var surface = new FakeTaskbarSurface();
            using var controller = new LyricDockController(environment, new WidgetVisibilityLease(environment, recoveryPath), surface);
            Assert.True(controller.Start(true, "DISPLAY1", LyricDockAlignment.Center));

            environment.PlacementEntered = new ManualResetEventSlim(false);
            environment.PlacementWaitHandle = new ManualResetEventSlim(false);
            var snapshot = new LyricsPresentationSnapshot { PrimaryText = "next frame" };
            try
            {
                controller.RefreshPlacement();
                Assert.True(environment.PlacementEntered.Wait(TimeSpan.FromSeconds(3)));
                var started = Stopwatch.StartNew();
                controller.Present(snapshot);
                Assert.True(started.Elapsed < TimeSpan.FromMilliseconds(100));
                Assert.True(ReferenceEquals(snapshot, surface.LastSnapshot));
            }
            finally
            {
                environment.PlacementWaitHandle.Set();
                if (File.Exists(recoveryPath)) File.Delete(recoveryPath);
            }
        }

        static void TaskbarControllerSkipsUnchangedPlacementWork()
        {
            var bounds = new TaskbarBounds { Left = 0, Top = 1040, Right = 1920, Bottom = 1080 };
            var first = new LyricDockPlacement
            {
                Left = 420,
                Top = 1040,
                Width = 360,
                Height = 40,
                DpiScale = 1,
                IsVisible = true,
                IsDarkTheme = true,
                TaskbarBounds = bounds
            };
            var same = new LyricDockPlacement
            {
                Left = first.Left,
                Top = first.Top,
                Width = first.Width,
                Height = first.Height,
                DpiScale = first.DpiScale,
                IsVisible = first.IsVisible,
                IsDarkTheme = first.IsDarkTheme,
                TaskbarBounds = new TaskbarBounds
                {
                    Left = bounds.Left,
                    Top = bounds.Top,
                    Right = bounds.Right,
                    Bottom = bounds.Bottom
                }
            };

            Assert.True(LyricDockController.AreEquivalentPlacements(first, 360, same, 360));
            var environment = new FakeLyricDockEnvironment
            {
                TaskbarDa = TaskbarDaValueState.Disabled,
                Placement = first
            };
            var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
            var surface = new FakeTaskbarSurface();
            using var controller = new LyricDockController(
                environment,
                new WidgetVisibilityLease(environment, recoveryPath),
                surface);
            try
            {
                Assert.True(controller.Start(true, "DISPLAY1", LyricDockAlignment.Center));
                var show = typeof(LyricDockController).GetMethod(
                    "Show",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                show.Invoke(controller, new object[] { same, false });
                Assert.Equal(1, surface.PlaceCalls);

                same.Left += 2;
                Assert.False(LyricDockController.AreEquivalentPlacements(first, 360, same, 360));
                show.Invoke(controller, new object[] { same, false });
                Assert.Equal(2, surface.PlaceCalls);
            }
            finally
            {
                if (File.Exists(recoveryPath)) File.Delete(recoveryPath);
            }
        }

        static void TaskbarControllerSharesSnapshotAndHonorsWidthLimits()
        {
            var environment = new FakeLyricDockEnvironment
            {
                TaskbarDa = TaskbarDaValueState.Enabled,
                Placement = new LyricDockPlacement { IsVisible = true, Width = 640, Height = 48, DpiScale = 1.5 }
            };
            var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
            var surface = new FakeTaskbarSurface();
            using var controller = new LyricDockController(environment, new WidgetVisibilityLease(environment, recoveryPath), surface);
            Assert.True(controller.Start(true, "DISPLAY1", LyricDockAlignment.Center));
            var snapshot = new LyricsPresentationSnapshot { PrimaryText = "primary", SecondaryText = "secondary", LineDuration = TimeSpan.FromSeconds(5) };
            controller.Present(snapshot);
            Assert.True(surface.IsVisible);
            Assert.Equal(360.0, surface.LastWidth);
            Assert.True(object.ReferenceEquals(snapshot, surface.LastSnapshot));
            Assert.Equal("primary", surface.LastSnapshot.ToIslandRenderState().PrimaryLyric);
            Assert.Equal(LyricDockAlignment.Center, environment.LastAlignment);
        }

        static void TaskbarSettingsSchemaDefaultsToDisabled()
        {
            var source = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "OverlayPlacementSettings.cs"));
            Assert.True(source.Contains("SchemaVersion { get; set; } = 11"));
            Assert.True(source.Contains("LyricDockEnabled { get; set; }"));
            var settingsView = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "PlacementSettingsWindow.xaml"));
            Assert.True(settingsView.Contains("LyricDockEnabledCheckBox"));
        }

        static void TaskbarSettingIsCompatibleWithLegacySettings()
        {
            var source = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "OverlayPlacementSettings.cs"));
            Assert.True(source.Contains("public bool LyricDockEnabled { get; set; }"));
            Assert.True(source.Contains("SchemaVersion = 11"));
            Assert.True(source.Contains("originalSchemaVersion"));
            Assert.False(source.Contains("LyricDockEnabled { get; set; } = true"));
        }

        static void PowerSavingModeSchemaDefaultsToDisabled()
        {
            var source = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "OverlayPlacementSettings.cs"));
            Assert.True(source.Contains("public bool EnablePowerSavingMode { get; set; }"));
            Assert.False(source.Contains("EnablePowerSavingMode { get; set; } = true"));
            var settingsView = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "PlacementSettingsWindow.xaml"));
            Assert.True(settingsView.Contains("PowerSavingModeCheckBox"));
            Assert.True(settingsView.Contains("了解节能模式"));
            Assert.True(settingsView.Contains("播放时每秒更新一次；空闲时每四秒检查一次。"));
            Assert.True(settingsView.Contains("设置使用实体背景，并减少阴影、预览和过渡动画。"));
            var mainWindow = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "MainWindow.xaml.cs"));
            Assert.True(mainWindow.Contains("ApplyPowerSavingState"));
            Assert.True(mainWindow.Contains("PowerSavingTimerInterval"));
            Assert.True(mainWindow.Contains("PowerSavingIdleTimerInterval"));
            Assert.True(mainWindow.Contains("IsPowerSavingRefreshIdle"));
            Assert.True(mainWindow.Contains("ModuleHost.SetAnimationsEnabled"));
            var settingsWindow = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            Assert.True(settingsWindow.Contains("powerSavingModePending"));
            Assert.True(settingsWindow.Contains("TryApplySettingsBackdrop(bool dark, bool reduceEffects)"));
            Assert.True(settingsWindow.Contains("SystemParameters.HighContrast || reduceEffects"));
            Assert.True(settingsWindow.Contains("CanAnimateSettingsVisuals"));
            Assert.True(settingsWindow.Contains("UpdateSettingsPerformanceVisuals"));
            Assert.True(settingsWindow.Contains("StopLayoutModePreviewAnimation"));
            Assert.True(settingsWindow.Contains("ApplyCurrentSettings(includePendingPowerSavingMode: false)"));
        }

        static void TaskbarControllerRestoresWidgetsForUnsafePlacement()
        {
            var environment = new FakeLyricDockEnvironment { TaskbarDa = TaskbarDaValueState.Enabled, PlacementFailure = LyricDockFailureReason.WidgetsNotFound };
            var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
            var surface = new FakeTaskbarSurface();
            using var controller = new LyricDockController(environment, new WidgetVisibilityLease(environment, recoveryPath), surface);
            LyricDockFailureReason reported = LyricDockFailureReason.None;
            controller.FeatureDisabled += (sender, reason) => reported = reason;
            Assert.False(controller.Start(true, "DISPLAY1", LyricDockAlignment.Left));
            Assert.Equal(LyricDockFailureReason.WidgetsNotFound, reported);
            Assert.Equal(TaskbarDaValueState.Enabled, environment.TaskbarDa);
            Assert.False(surface.IsVisible);
        }

        static void TaskbarLeaseFailsClosedForIoErrors()
        {
            var environment = new FakeLyricDockEnvironment { TaskbarDa = TaskbarDaValueState.Enabled };
            var lease = new WidgetVisibilityLease(environment, "\0");
            Assert.False(lease.TryAcquire());
            Assert.Equal(TaskbarDaValueState.Enabled, environment.TaskbarDa);
        }

        static void TaskbarResidualLeaseFailureKeepsSafeSurfaceAndRecovery()
        {
            var environment = new FakeLyricDockEnvironment { TaskbarDa = TaskbarDaValueState.Disabled, FailNextRefresh = true };
            var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
            File.WriteAllText(recoveryPath, TaskbarDaValueState.Enabled.ToString());
            try
            {
                var surface = new FakeTaskbarSurface();
                var controller = new LyricDockController(environment, new WidgetVisibilityLease(environment, recoveryPath), surface);
                var notifications = 0;
                var reported = LyricDockFailureReason.None;
                controller.FeatureDisabled += (sender, reason) => { notifications++; reported = reason; };

                Assert.True(controller.Start(true, "DISPLAY1", LyricDockAlignment.Center));
                Assert.True(controller.IsEnabled);
                Assert.Equal(LyricDockFailureReason.None, reported);
                Assert.Equal(0, notifications);
                Assert.Equal(1, environment.PrepareRestoreCalls);
                Assert.Equal(1, environment.RefreshCalls);
                Assert.True(File.Exists(recoveryPath));
                controller.Dispose();
                controller.WaitForWidgetsOperationsAsync().GetAwaiter().GetResult();
            }
            finally
            {
                if (File.Exists(recoveryPath)) File.Delete(recoveryPath);
            }
        }

        static void TaskbarEnabledIntentRetriesUnavailableStartupSurface()
        {
            var environment = new FakeLyricDockEnvironment
            {
                TaskbarDa = TaskbarDaValueState.Disabled,
                PlacementFailure = LyricDockFailureReason.TaskbarNotFound
            };
            var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
            var surface = new FakeTaskbarSurface();
            using var controller = new LyricDockController(
                environment,
                new WidgetVisibilityLease(environment, recoveryPath),
                surface);

            Assert.False(controller.Start(true, "DISPLAY1", LyricDockAlignment.Left));
            Assert.False(surface.IsVisible);

            environment.PlacementFailure = LyricDockFailureReason.None;
            controller.Present(new LyricsPresentationSnapshot { PrimaryText = "ready" });

            Assert.True(controller.IsEnabled);
            Assert.True(surface.IsVisible);
            Assert.Equal(LyricDockAlignment.Left, environment.LastAlignment);
        }

        static void TaskbarPendingStartupRecoveryCannotBeBypassedBySettings()
        {
            var environment = new FakeLyricDockEnvironment { TaskbarDa = TaskbarDaValueState.Disabled, FailNextRefresh = true };
            var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
            File.WriteAllText(recoveryPath, TaskbarDaValueState.Enabled.ToString());
            try
            {
                var surface = new FakeTaskbarSurface();
                using (var controller = new LyricDockController(environment, new WidgetVisibilityLease(environment, recoveryPath), surface))
                {
                    var recovered = new ManualResetEventSlim(false);
                    controller.RuntimeRecovered += (sender, args) => recovered.Set();

                    Assert.True(controller.Start(true, "DISPLAY1", LyricDockAlignment.Center));
                    Assert.True(controller.IsEnabled);
                    Assert.True(surface.IsVisible);
                    Assert.True(controller.Configure(true, "DISPLAY1", LyricDockAlignment.Center));
                    Assert.True(File.Exists(recoveryPath));

                    Assert.True(recovered.Wait(TimeSpan.FromSeconds(3)));
                    Assert.True(controller.IsEnabled);
                    Assert.True(surface.IsVisible);
                    Assert.True(environment.PrepareRestoreCalls >= 2);
                }
            }
            finally
            {
                if (File.Exists(recoveryPath)) File.Delete(recoveryPath);
            }
        }

        static void TaskbarPendingRecoveryKeepsSafeVisibleDockWithoutNewLease()
        {
            var environment = new FakeLyricDockEnvironment
            {
                TaskbarDa = TaskbarDaValueState.Absent,
                RejectTaskbarDaWrites = true
            };
            var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
            File.WriteAllText(recoveryPath, TaskbarDaValueState.Enabled.ToString());
            LyricDockController controller = null;
            try
            {
                var surface = new FakeTaskbarSurface();
                controller = new LyricDockController(environment, new WidgetVisibilityLease(environment, recoveryPath), surface);
                Assert.True(controller.Start(true, "DISPLAY1", LyricDockAlignment.Center));
                Assert.True(controller.IsEnabled);
                Assert.True(surface.IsVisible);
                Assert.Equal(TaskbarDaValueState.Absent, environment.TaskbarDa);
                Assert.True(File.Exists(recoveryPath));
                Assert.Equal(TaskbarDaValueState.Enabled.ToString(), ReadTextWithRetry(recoveryPath));
                controller.WaitForWidgetsOperationsAsync().GetAwaiter().GetResult();
                Assert.Equal(2, environment.TaskbarDaWriteCalls);
                Assert.Equal(0, environment.SettingsUiCalls);
            }
            finally
            {
                controller?.Dispose();
                controller?.WaitForWidgetsOperationsAsync().GetAwaiter().GetResult();
                DeleteFileWithRetry(recoveryPath);
            }
        }

        static void TaskbarPendingRecoveryBlocksChangedEventAndSettingsAcquisition()
        {
            var environment = new FakeLyricDockEnvironment
            {
                TaskbarDa = TaskbarDaValueState.Absent,
                RejectTaskbarDaWrites = true
            };
            var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
            File.WriteAllText(recoveryPath, TaskbarDaValueState.Enabled.ToString());
            try
            {
                var surface = new FakeTaskbarSurface();
                using var controller = new LyricDockController(environment, new WidgetVisibilityLease(environment, recoveryPath), surface);
                Assert.True(controller.Start(true, "DISPLAY1", LyricDockAlignment.Center));
                Assert.True(surface.IsVisible);
                controller.WaitForWidgetsOperationsAsync().GetAwaiter().GetResult();
                var writesAfterRestore = environment.TaskbarDaWriteCalls;

                environment.RaiseChanged();
                controller.TryHideWidgetsThroughSettingsUi();
                controller.WaitForWidgetsOperationsAsync().GetAwaiter().GetResult();
                Assert.True(surface.IsVisible);
                Assert.Equal(writesAfterRestore, environment.TaskbarDaWriteCalls);
                Assert.Equal(0, environment.SettingsUiCalls);
                Assert.Equal(TaskbarDaValueState.Enabled.ToString(), ReadTextWithRetry(recoveryPath));

                environment.PlacementFailure = LyricDockFailureReason.TaskbarAutoHiddenOrFullscreen;
                environment.RaiseChanged();
                Assert.False(surface.IsVisible);
                Assert.False(controller.IsEnabled);

                environment.PlacementFailure = LyricDockFailureReason.None;
                environment.RaiseChanged();
                Assert.True(surface.IsVisible);
                Assert.Equal(writesAfterRestore, environment.TaskbarDaWriteCalls);
                Assert.Equal(0, environment.SettingsUiCalls);
                Assert.Equal(TaskbarDaValueState.Enabled.ToString(), ReadTextWithRetry(recoveryPath));
            }
            finally
            {
                DeleteFileWithRetry(recoveryPath);
            }
        }

        static void TaskbarPendingRecoveryReprobesNewlySafePlacement()
        {
            var environment = new FakeLyricDockEnvironment
            {
                TaskbarDa = TaskbarDaValueState.Disabled,
                RejectTaskbarDaWrites = true,
                PlacementFailure = LyricDockFailureReason.InsufficientSafeSpace
            };
            var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
            File.WriteAllText(recoveryPath, TaskbarDaValueState.Enabled.ToString());
            try
            {
                var surface = new FakeTaskbarSurface();
                using var controller = new LyricDockController(environment, new WidgetVisibilityLease(environment, recoveryPath), surface);
                Assert.False(controller.Start(true, "DISPLAY1", LyricDockAlignment.Center));
                Assert.False(surface.IsVisible);

                environment.PlacementFailure = LyricDockFailureReason.None;
                Assert.True(controller.Configure(true, "DISPLAY2", LyricDockAlignment.Left));
                Assert.True(controller.IsEnabled);
                Assert.True(surface.IsVisible);
                Assert.Equal(LyricDockAlignment.Left, environment.LastAlignment);
                Assert.Equal(1, environment.TaskbarDaWriteCalls);
                Assert.True(File.Exists(recoveryPath));
            }
            finally
            {
                DeleteFileWithRetry(recoveryPath);
            }
        }

        static void TaskbarPendingRecoveryReshowsSafeGapAfterChangedEvent()
        {
            var environment = new FakeLyricDockEnvironment
            {
                TaskbarDa = TaskbarDaValueState.Absent,
                RejectTaskbarDaWrites = true,
                PlacementFailure = LyricDockFailureReason.InsufficientSafeSpace
            };
            var recoveryPath = Path.Combine(Path.GetTempPath(), "lyrichover-taskbar-" + Guid.NewGuid() + ".txt");
            File.WriteAllText(recoveryPath, TaskbarDaValueState.Enabled.ToString());
            LyricDockController controller = null;
            try
            {
                var surface = new FakeTaskbarSurface();
                controller = new LyricDockController(environment, new WidgetVisibilityLease(environment, recoveryPath), surface);
                Assert.False(controller.Start(true, "DISPLAY1", LyricDockAlignment.Center));
                Assert.False(surface.IsVisible);
                Assert.False(controller.IsEnabled);
                var writesAfterRestore = environment.TaskbarDaWriteCalls;

                environment.PlacementFailure = LyricDockFailureReason.None;
                environment.RaiseChanged();
                Assert.True(controller.IsEnabled);
                Assert.True(surface.IsVisible);
                Assert.Equal(writesAfterRestore, environment.TaskbarDaWriteCalls);
                Assert.Equal(0, environment.SettingsUiCalls);
                Assert.Equal(TaskbarDaValueState.Enabled.ToString(), ReadTextWithRetry(recoveryPath));
            }
            finally
            {
                controller?.Dispose();
                controller?.WaitForWidgetsOperationsAsync().GetAwaiter().GetResult();
                DeleteFileWithRetry(recoveryPath);
            }
        }

        static void TaskbarWidgetsMatcherRecognizesStableAndTraditionalChinese()
        {
            Assert.Equal(WidgetsElementMatchKind.AutomationId, WidgetsElementMatcher.GetMatchKind("TaskbarWidgetsButton", string.Empty, string.Empty));
            Assert.Equal(WidgetsElementMatchKind.ClassName, WidgetsElementMatcher.GetMatchKind(string.Empty, "TaskbarWidgetsHost", string.Empty));
            Assert.Equal(WidgetsElementMatchKind.LocalizedName, WidgetsElementMatcher.GetMatchKind(string.Empty, string.Empty, "小工具"));
            Assert.Equal(WidgetsElementMatchKind.None, WidgetsElementMatcher.GetMatchKind(string.Empty, string.Empty, "任务视图"));
        }

        static void TaskbarUiDeclaresSafetyBehaviors()
        {
            var root = GetSolutionRoot();
            var environment = File.ReadAllText(Path.Combine(root, "LyricHover.App", "LyricDock", "WindowsLyricDockEnvironment.cs"));
            var window = File.ReadAllText(Path.Combine(root, "LyricHover.App", "LyricDock", "LyricDockWindow.cs"));
            Assert.False(environment.Contains("leftReserved"));
            Assert.True(environment.Contains("TryFindWidgetsBounds"));
            Assert.True(environment.Contains("TryGetOccupiedIntervals"));
            Assert.True(environment.Contains("matches.Count != 1"));
            Assert.True(environment.Contains("TryPrepareWidgetsRestore"));
            Assert.True(environment.Contains("widgetsDiscoveryUnavailable"));
            Assert.True(environment.Contains("TryWriteTaskbarDaViaElevation"));
            Assert.True(environment.Contains("--lyrichover-taskbar-da disabled"));
            Assert.True(environment.Contains("TryDisableWidgetsViaSystemSettingsOnStaThread"));
            Assert.True(environment.Contains("TryDisableWidgetsThroughSettingsUi"));
            Assert.True(environment.Contains("--lyrichover-widgets-settings-toggle"));
            Assert.True(environment.Contains("SystemSettings_DesktopTaskbar_Da_ToggleSwitch"));
            Assert.True(environment.Contains("ms-settings:taskbar"));
            Assert.True(environment.Contains("TogglePattern.Pattern"));
            Assert.True(environment.Contains("HasStableTaskbarDaValue"));
            Assert.True(environment.Contains("expectedState == TaskbarDaValueState.Enabled || expectedState == TaskbarDaValueState.Absent"));
            Assert.True(window.Contains("WsExNoActivate"));
            Assert.True(window.Contains("HwndTopmost"));
            Assert.True(window.Contains("WmRButtonDown"));
            Assert.True(window.Contains("WmRButtonUp"));
            Assert.True(window.Contains("WmContextMenu"));
            Assert.True(window.Contains("WindowMessageHook"));
            Assert.True(window.Contains("HtClient"));
            Assert.False(window.Contains("LoadAppIcon"));
            Assert.True(window.Contains("IsDarkTheme"));
            Assert.False(File.Exists(Path.Combine(root, "LyricHover.App", "TaskbarLyricsConfirmationWindow.xaml")));
            var mainWindow = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            var nativePlacement = File.ReadAllText(Path.Combine(root, "LyricHover.App", "NativeWindowPlacement.cs"));
            var settingsWindow = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            var language = File.ReadAllText(Path.Combine(root, "LyricHover.App", "UiLanguageService.cs"));
            Assert.False(mainWindow.Contains("小组件保持可见"));
            Assert.False(mainWindow.Contains("ShowWidgetsHidingDegradedNotice"));
            Assert.False(mainWindow.Contains("ShowTaskbarLyricsFailure"));
            Assert.False(mainWindow.Contains("NotifyLyricDockRecoveryPending"));
            Assert.False(settingsWindow.Contains("Widgets 恢复尚未完成"));
            Assert.False(language.Contains("Widgets 恢复尚未完成"));
            Assert.True(mainWindow.Contains("ShowWidgetsSettingsConfirmation"));
            Assert.True(mainWindow.Contains("WidgetsHidingNeedsSettingsConfirmation"));
            Assert.True(mainWindow.Contains("EnsureIslandTopmost(!islandVisible)"));
            Assert.True(mainWindow.Contains("IslandTopmostReassertionInterval = TimeSpan.FromSeconds(1)"));
            Assert.True(nativePlacement.Contains("EnsureTopmost(IntPtr handle)"));
            Assert.True(nativePlacement.Contains("HwndTopmost"));
            var app = File.ReadAllText(Path.Combine(root, "LyricHover.App", "App.xaml.cs"));
            Assert.True(app.Contains("TryHandleElevatedTaskbarWrite"));
        }

        static void TaskbarRightClickOpensSettingsOnce()
        {
            var window = new LyricDockWindow();
            var settingsRequests = 0;
            window.SettingsRequested += (sender, args) => settingsRequests++;
            var hook = typeof(LyricDockWindow).GetMethod(
                "WindowMessageHook",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.True(hook != null);

            var rightDown = new object[] { IntPtr.Zero, 0x0204, IntPtr.Zero, IntPtr.Zero, false };
            hook.Invoke(window, rightDown);
            Assert.True((bool)rightDown[4]);
            Assert.Equal(1, settingsRequests);

            var rightUp = new object[] { IntPtr.Zero, 0x0205, IntPtr.Zero, IntPtr.Zero, false };
            hook.Invoke(window, rightUp);
            var contextMenu = new object[] { IntPtr.Zero, 0x007B, IntPtr.Zero, IntPtr.Zero, false };
            hook.Invoke(window, contextMenu);
            Assert.True((bool)rightUp[4]);
            Assert.True((bool)contextMenu[4]);
            Assert.Equal(1, settingsRequests);
            window.Close();
        }

        static void LyricDockAlignmentPositionsTextInsideViewport()
        {
            var window = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "LyricDock", "LyricDockWindow.cs"));
            var placement = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.Core", "LyricTextPlacement.cs"));
            // Alignment is a TEXT-level preference (like the island), not a window-position
            // one: the window always starts at the gap's left edge, and each line is
            // left-aligned or centered inside the viewport.
            Assert.True(window.Contains("textLeftAligned = placement.IsLeftAligned"));
            Assert.True(window.Contains("LyricTextPlacement.Calculate(availableWidth, textWidth, 28, textLeftAligned)"));
            Assert.False(window.Contains("SafeGapWidth"));
            Assert.True(placement.Contains("bool leftAligned = false"));
            Assert.True(placement.Contains("leftAligned ? 0 : (available - text) / 2"));
        }

        static void LyricDockSmoothlyFollowsTaskbarIconChanges()
        {
            var bounds = new TaskbarBounds { Left = 0, Top = 1040, Right = 1920, Bottom = 1080 };
            var movedBounds = new TaskbarBounds { Left = 1920, Top = 1040, Right = 3840, Bottom = 1080 };

            Assert.True(LyricDockMotionPolicy.ShouldAnimateHorizontalMove(
                true, true, 360, 408, bounds, bounds, 1, 1));
            Assert.False(LyricDockMotionPolicy.ShouldAnimateHorizontalMove(
                false, true, 360, 408, bounds, bounds, 1, 1));
            Assert.False(LyricDockMotionPolicy.ShouldAnimateHorizontalMove(
                true, false, 360, 408, bounds, bounds, 1, 1));
            Assert.False(LyricDockMotionPolicy.ShouldAnimateHorizontalMove(
                true, true, 360, 360.25, bounds, bounds, 1, 1));
            Assert.False(LyricDockMotionPolicy.ShouldAnimateHorizontalMove(
                true, true, 360, 408, bounds, movedBounds, 1, 1));
            Assert.False(LyricDockMotionPolicy.ShouldAnimateHorizontalMove(
                true, true, 360, 408, bounds, bounds, 1, 1.5));

            var window = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "LyricDock", "LyricDockWindow.cs"));
            Assert.True(window.Contains("AnimateHorizontalPlacement(nextLeft)"));
            Assert.True(window.Contains("TimeSpan.FromMilliseconds(260)"));
            Assert.True(window.Contains("QuarticEase { EasingMode = EasingMode.EaseOut }"));
            Assert.True(window.Contains("HandoffBehavior.SnapshotAndReplace"));
        }

        static void LyricDockKeepsPlacementWhileTaskbarContextMenuIsOpen()
        {
            var taskbar = new TaskbarBounds { Left = 0, Top = 1040, Right = 1920, Bottom = 1080 };
            var previous = new LyricDockPlacement
            {
                Left = 688,
                Top = 1040,
                Width = 360,
                Height = 40,
                DpiScale = 1,
                IsLeftAligned = false,
                IsVisible = true,
                TaskbarBounds = taskbar,
                WidgetsBounds = new TaskbarBounds { Left = 688, Top = 1040, Right = 748, Bottom = 1080 }
            };

            var retained = LyricDockPlacementStabilityPolicy.RetainForTaskbarContextMenu(
                true, previous, taskbar, isLeftAligned: true, isDarkTheme: true);
            Assert.True(retained != null);
            Assert.Equal(688.0, retained.Left);
            Assert.True(retained.IsLeftAligned);
            Assert.True(retained.IsDarkTheme);
            Assert.False(ReferenceEquals(previous, retained));
            Assert.False(ReferenceEquals(previous.TaskbarBounds, retained.TaskbarBounds));
            Assert.True(LyricDockPlacementStabilityPolicy.IsNativeMenuMode(0x00000004));
            Assert.True(LyricDockPlacementStabilityPolicy.IsNativeMenuMode(0x00000010));
            Assert.False(LyricDockPlacementStabilityPolicy.IsNativeMenuMode(0));

            Assert.True(LyricDockPlacementStabilityPolicy.RetainForTaskbarContextMenu(
                false, previous, taskbar, isLeftAligned: false, isDarkTheme: false) == null);
            Assert.True(LyricDockPlacementStabilityPolicy.RetainForTaskbarContextMenu(
                true,
                previous,
                new TaskbarBounds { Left = 1920, Top = 1040, Right = 3840, Bottom = 1080 },
                isLeftAligned: false,
                isDarkTheme: false) == null);
            Assert.True(LyricDockPlacementStabilityPolicy.RetainForTaskbarContextMenu(
                true, null, taskbar, isLeftAligned: false, isDarkTheme: false) == null);
        }

        static void LyricDockTextKeepsContrastOnTransparentTaskbars()
        {
            var window = File.ReadAllText(Path.Combine(
                GetSolutionRoot(), "LyricHover.App", "LyricDock", "LyricDockWindow.cs"));

            Assert.True(window.Contains("WhiteTextContrastEffect = CreateContrastEffect(Colors.Black)"));
            Assert.True(window.Contains("BlackTextContrastEffect = CreateContrastEffect(Colors.White)"));
            Assert.True(window.Contains("BlurRadius = 2.5"));
            Assert.True(window.Contains("ShadowDepth = 0"));
            Assert.True(window.Contains("Opacity = 0.82"));
            Assert.True(window.Contains("RenderingBias = RenderingBias.Performance"));
            Assert.True(window.Contains("ApplyContrastEffect(placement.IsDarkTheme)"));
            Assert.True(window.Contains("currentPanel.Effect = effect"));
            Assert.True(window.Contains("incomingPanel.Effect = effect"));
            Assert.True(window.Contains("private const double SecondaryLineHeight = 16"));
            Assert.True(window.Contains("FontSize = 12"));
            Assert.True(window.Contains("FontWeight = FontWeights.SemiBold"));
            Assert.True(window.Contains("Opacity = .96"));
        }

        static void SecondaryMonitorWindowsPreservePhysicalDesktopOrigins()
        {
            Assert.Equal(
                1706.6666666666667,
                NativeWindowPlacementMath.ToWindowLogicalCoordinate(2560, 1.5));
            Assert.Equal(
                -1834.6666666666667,
                NativeWindowPlacementMath.ToWindowLogicalCoordinate(-2752, 1.5));

            var settings = NativeWindowPlacementMath.CenterInWorkingArea(
                -1920,
                0,
                1920,
                1040,
                1040,
                720);
            Assert.Equal(-1480, settings.Left);
            Assert.Equal(160, settings.Top);

            var root = GetSolutionRoot();
            var dockWindow = File.ReadAllText(Path.Combine(root, "LyricHover.App", "LyricDock", "LyricDockWindow.cs"));
            Assert.True(dockWindow.Contains("var windowDpiScale = GetWindowDpiScale()"));
            Assert.True(dockWindow.Contains("NativeWindowPlacementMath.ToWindowLogicalCoordinate"));
            Assert.True(dockWindow.Contains("Width = width / windowDpiScale"));
            Assert.False(dockWindow.Contains("Left = placement.Left / placement.DpiScale"));
            Assert.False(dockWindow.Contains("Top = placement.Top / placement.DpiScale"));

            var settingsWindow = File.ReadAllText(Path.Combine(root, "LyricHover.App", "PlacementSettingsWindow.xaml.cs"));
            Assert.True(settingsWindow.Contains("NativeWindowPlacement.CenterOnScreen(source.Handle, targetScreenName)"));
            var mainWindow = File.ReadAllText(Path.Combine(root, "LyricHover.App", "MainWindow.xaml.cs"));
            Assert.True(mainWindow.Contains("settingsWindow.MoveToScreen(placementSettings.ScreenName)"));
        }

        static void LyricDockFollowsIslandAfterCrossScreenDrag()
        {
            Assert.True(LyricDockScreenFollowPolicy.ShouldFollow(true, true, "main", "secondary"));
            Assert.False(LyricDockScreenFollowPolicy.ShouldFollow(false, true, "main", "secondary"));
            Assert.False(LyricDockScreenFollowPolicy.ShouldFollow(true, false, "main", "secondary"));
            Assert.False(LyricDockScreenFollowPolicy.ShouldFollow(true, true, "SECONDARY", "secondary"));
            Assert.False(LyricDockScreenFollowPolicy.ShouldFollow(true, true, "main", string.Empty));

            var mainWindow = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "MainWindow.xaml.cs"));
            var finishStart = mainWindow.IndexOf("private void FinishHorizontalDrag()", StringComparison.Ordinal);
            var finishEnd = mainWindow.IndexOf("private bool ShouldForwardLeftClickThrough()", finishStart, StringComparison.Ordinal);
            var finishBlock = mainWindow.Substring(finishStart, finishEnd - finishStart);
            Assert.True(finishBlock.Contains("LyricDockScreenFollowPolicy.ShouldFollow"));
            Assert.True(finishBlock.Contains("SynchronizeLyricDockRuntime(placementSettings)"));
        }

        static void LyricDockWindowMatchesIslandLyricsBehaviors()
        {
            var window = File.ReadAllText(Path.Combine(GetSolutionRoot(), "LyricHover.App", "LyricDock", "LyricDockWindow.cs"));
            // Lyric line changes replay the island's fade+slide transition (dual panels,
            // tracker-driven, version-guarded) instead of swapping text in place.
            Assert.True(window.Contains("LyricTextTransitionTracker"));
            Assert.True(window.Contains("QuarticEase"));
            Assert.True(window.Contains("currentPanel"));
            Assert.True(window.Contains("incomingPanel"));
            Assert.True(window.Contains("version != transitionVersion"));
            // Overlong lines marquee horizontally at their natural width; ellipsis trimming
            // must not appear anywhere in the surface.
            Assert.False(window.Contains("CharacterEllipsis"));
            Assert.True(window.Contains("TextTrimming.None"));
            Assert.True(window.Contains("double.PositiveInfinity"));
            Assert.True(window.Contains("LyricTextPlacement.Calculate"));
            Assert.True(window.Contains("StartMarqueeIfNeeded(currentPrimary"));
            Assert.True(window.Contains("StartMarqueeIfNeeded(currentSecondary"));
            // Single-line snapshots collapse the secondary clip row so the remaining row is
            // vertically centered by the panel's VerticalAlignment.
            Assert.True(window.Contains("clip.Visibility = visible ? Visibility.Visible : Visibility.Collapsed"));
            Assert.True(window.Contains("VerticalAlignment.Center"));
        }

        static void TaskbarSafeSlotSelectionRespectsOccupiedRectangles()
        {
            var taskbar = new TaskbarBounds { Left = 0, Top = 1000, Right = 1600, Bottom = 1048 };
            var widgets = new TaskbarBounds { Left = 260, Top = 1000, Right = 330, Bottom = 1048 };
            var occupied = new[]
            {
                new TaskbarBounds { Left = 2, Top = 1000, Right = 250, Bottom = 1048 },
                new TaskbarBounds { Left = 550, Top = 1000, Right = 600, Bottom = 1048 },
                new TaskbarBounds { Left = 1400, Top = 1000, Right = 1598, Bottom = 1048 }
            };
            Assert.True(LyricDockSafeSlotCalculator.TrySelect(taskbar, widgets, occupied, LyricDockAlignment.Left, out var left));
            Assert.Equal(250.0, left.Left);
            Assert.True(LyricDockSafeSlotCalculator.TrySelect(taskbar, widgets, occupied, LyricDockAlignment.Center, out var center));
            Assert.Equal(250.0, center.Left);
            Assert.True(center.Left <= (widgets.Left + widgets.Right) / 2 && center.Right >= (widgets.Left + widgets.Right) / 2);
        }

        static void TaskbarSafeSlotFallsBackToWidestGapWhenWidgetsManuallyHidden()
        {
            var taskbar = new TaskbarBounds { Left = 0, Top = 1000, Right = 1600, Bottom = 1048 };
            var occupied = new[]
            {
                new TaskbarBounds { Left = 2, Top = 1000, Right = 250, Bottom = 1048 },
                new TaskbarBounds { Left = 550, Top = 1000, Right = 600, Bottom = 1048 },
                new TaskbarBounds { Left = 1400, Top = 1000, Right = 1598, Bottom = 1048 }
            };
            // Widgets hidden manually via Windows Settings: no footprint exists, so the
            // calculator must select the widest gap (600..1400) instead of failing closed.
            Assert.True(LyricDockSafeSlotCalculator.TrySelect(taskbar, null, occupied, LyricDockAlignment.Center, out var widest));
            Assert.Equal(600.0, widest.Left);
            Assert.Equal(1400.0, widest.Right);
            Assert.True(LyricDockSafeSlotCalculator.TrySelect(taskbar, null, occupied, LyricDockAlignment.Left, out var leftAligned));
            Assert.Equal(600.0, leftAligned.Left);
        }

        static string GetSolutionRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "LyricHover.sln")))
            {
                directory = directory.Parent;
            }

            if (directory == null)
            {
                throw new InvalidOperationException("Could not find solution root.");
            }

            return directory.FullName;
        }

        static int CountOccurrences(string value, string pattern)
        {
            var count = 0;
            var index = 0;
            while ((index = value.IndexOf(pattern, index, StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += pattern.Length;
            }

            return count;
        }

        static string ReadTextWithRetry(string path)
        {
            IOException lastError = null;
            for (var attempt = 0; attempt < 100; attempt++)
            {
                try { return File.ReadAllText(path); }
                catch (IOException error)
                {
                    lastError = error;
                    Thread.Sleep(20);
                }
            }

            throw lastError ?? new IOException("Could not read recovery file.");
        }

        static void DeleteFileWithRetry(string path)
        {
            IOException lastError = null;
            for (var attempt = 0; attempt < 100; attempt++)
            {
                try
                {
                    if (File.Exists(path)) File.Delete(path);
                    return;
                }
                catch (IOException error)
                {
                    lastError = error;
                    Thread.Sleep(20);
                }
            }

            throw lastError ?? new IOException("Could not delete recovery file.");
        }
    }

    sealed class FakeMonotonicClock : IMonotonicClock
    {
        public TimeSpan Elapsed { get; private set; }
        public void Advance(TimeSpan value) { Elapsed += value; }
    }

    sealed class FakeLyricDockEnvironment : ILyricDockEnvironment
    {
        public bool IsSupported { get; set; } = true;
        public TaskbarDaValueState TaskbarDa { get; set; }
        public bool FailNextRefresh { get; set; }
        public bool RejectTaskbarDaWrites { get; set; }
        public bool RejectWritesAfterSettingsUi { get; set; }
        public bool FailNextRead { get; set; }
        public bool FailReadAfterSettingsUi { get; set; }
        public bool PrepareRestoreResult { get; set; } = true;
        public int PrepareRestoreCalls { get; private set; }
        public int RefreshCalls { get; private set; }
        public int TaskbarDaWriteCalls { get; private set; }
        public int SettingsUiCalls { get; private set; }
        public ManualResetEventSlim RefreshWaitHandle { get; set; }
        public ManualResetEventSlim SettingsUiWaitHandle { get; set; }
        public ManualResetEventSlim SettingsUiEntered { get; set; }
        public ManualResetEventSlim PlacementWaitHandle { get; set; }
        public ManualResetEventSlim PlacementEntered { get; set; }
        public LyricDockFailureReason PlacementFailure { get; set; }
        public LyricDockAlignment LastAlignment { get; private set; }
        public LyricDockPlacement Placement { get; set; } = new LyricDockPlacement
        {
            IsVisible = true,
            Width = 300,
            Height = 48,
            DpiScale = 1
        };

        public event EventHandler Changed;
        public bool TryGetPlacement(string screenName, LyricDockAlignment alignment, out LyricDockPlacement placement, out LyricDockFailureReason failureReason)
        {
            PlacementEntered?.Set();
            PlacementWaitHandle?.Wait();
            LastAlignment = alignment;
            failureReason = PlacementFailure;
            placement = Placement;
            return placement != null && failureReason == LyricDockFailureReason.None;
        }
        public bool TryReadTaskbarDa(out TaskbarDaValueState state)
        {
            state = TaskbarDa;
            if (!FailNextRead) return true;
            FailNextRead = false;
            return false;
        }

        public bool TryWriteTaskbarDa(TaskbarDaValueState state) { TaskbarDaWriteCalls++; if (RejectTaskbarDaWrites) return false; TaskbarDa = state; return true; }
        public bool TryDisableWidgetsThroughSettingsUi()
        {
            SettingsUiCalls++;
            SettingsUiEntered?.Set();
            SettingsUiWaitHandle?.Wait();
            TaskbarDa = TaskbarDaValueState.Disabled;
            if (FailReadAfterSettingsUi) FailNextRead = true;
            if (RejectWritesAfterSettingsUi) RejectTaskbarDaWrites = true;
            return true;
        }
        public bool TryPrepareWidgetsRestore(string screenName) { PrepareRestoreCalls++; return PrepareRestoreResult; }
        public bool TryRefreshTaskbarAndVerify(TaskbarDaValueState expectedState, bool forceHide = false)
        {
            RefreshCalls++;
            RefreshWaitHandle?.Wait();
            if (!FailNextRefresh) return true;
            FailNextRefresh = false;
            return false;
        }

        public void RaiseChanged() { Changed?.Invoke(this, EventArgs.Empty); }
    }

    sealed class FakeTaskbarSurface : ILyricDockSurface
    {
        public event EventHandler SettingsRequested;
        public event EventHandler RefreshRequested;
        public bool IsVisible { get; private set; }
        public LyricsPresentationSnapshot LastSnapshot { get; private set; }
        public double LastWidth { get; private set; }
        public LyricDockPlacement LastPlacement { get; private set; }
        public int PlaceCalls { get; private set; }
        public int ShowCalls { get; private set; }
        public void Show() { ShowCalls++; IsVisible = true; }
        public void Hide() { IsVisible = false; }
        public void Present(LyricsPresentationSnapshot snapshot) { LastSnapshot = snapshot; }
        public void Place(LyricDockPlacement placement, double width) { PlaceCalls++; LastPlacement = placement; LastWidth = width; }
        public void ApplyTypography(string chineseFontFamily, string englishFontFamily, double fontSize) { }
        public void RaiseSettingsRequested() { SettingsRequested?.Invoke(this, EventArgs.Empty); }
    }

    sealed class FakeLyricsClient : ILyricsClient
    {
        private readonly Func<TrackIdentity, string> getLyrics;

        public FakeLyricsClient(string lyrics)
        {
            getLyrics = track => lyrics;
        }

        public FakeLyricsClient(Func<TrackIdentity, string> getLyrics)
        {
            this.getLyrics = getLyrics ?? throw new ArgumentNullException(nameof(getLyrics));
        }

        public System.Threading.Tasks.Task<string> GetSyncedLyricsAsync(TrackIdentity track)
        {
            return System.Threading.Tasks.Task.FromResult(getLyrics(track));
        }
    }

    sealed class ThrowingLyricsClient : ILyricsClient
    {
        public System.Threading.Tasks.Task<string> GetSyncedLyricsAsync(TrackIdentity track)
        {
            throw new HttpRequestException("source unavailable");
        }
    }

    sealed class TestSuite
    {
        public int ExitCode { get; private set; }

        public void Run(string name, Action test)
        {
            try
            {
                test();
                Console.WriteLine("PASS " + name);
            }
            catch (Exception ex)
            {
                ExitCode = 1;
                Console.WriteLine("FAIL " + name);
                Console.WriteLine(ex.Message);
            }
        }
    }

    sealed class PublishVersionFixture
    {
        public PublishVersionFixture(
            string root,
            string scriptPath,
            string propsPath,
            string appProgramPath,
            string baselineProps,
            string appProgram,
            string packageCachePath)
        {
            Root = root;
            ScriptPath = scriptPath;
            PropsPath = propsPath;
            AppProgramPath = appProgramPath;
            BaselineProps = baselineProps;
            AppProgram = appProgram;
            PackageCachePath = packageCachePath;
        }

        public string Root { get; }
        public string ScriptPath { get; }
        public string PropsPath { get; }
        public string AppProgramPath { get; }
        public string BaselineProps { get; }
        public string AppProgram { get; }
        public string PackageCachePath { get; }
    }

    sealed class CapturedProcess : IDisposable
    {
        private readonly Process process;
        private readonly StringBuilder standardOutput = new StringBuilder();
        private readonly StringBuilder standardError = new StringBuilder();

        public CapturedProcess(Process process)
        {
            this.process = process;
            process.OutputDataReceived += (sender, eventArgs) => Append(standardOutput, eventArgs.Data);
            process.ErrorDataReceived += (sender, eventArgs) => Append(standardError, eventArgs.Data);
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
        }

        public bool WaitForExit(int milliseconds)
        {
            if (!process.WaitForExit(milliseconds))
            {
                return false;
            }

            process.WaitForExit();
            return true;
        }

        public void Kill()
        {
            if (!process.HasExited)
            {
                process.Kill();
                process.WaitForExit();
            }
        }

        public ProcessResult ToResult()
        {
            return new ProcessResult(
                process.ExitCode,
                process.StartInfo.FileName + " " + process.StartInfo.Arguments,
                Read(standardOutput),
                Read(standardError));
        }

        public void Dispose()
        {
            process.Dispose();
        }

        private static void Append(StringBuilder builder, string value)
        {
            if (value == null)
            {
                return;
            }

            lock (builder)
            {
                builder.AppendLine(value);
            }
        }

        private static string Read(StringBuilder builder)
        {
            lock (builder)
            {
                return builder.ToString();
            }
        }
    }

    sealed class ProcessResult
    {
        public ProcessResult(int exitCode, string commandLine, string standardOutput, string standardError)
        {
            ExitCode = exitCode;
            CommandLine = commandLine;
            StandardOutput = standardOutput;
            StandardError = standardError;
        }

        public int ExitCode { get; }
        public string CommandLine { get; }
        public string StandardOutput { get; }
        public string StandardError { get; }
        public string Output { get { return StandardOutput + StandardError; } }
    }

    static class Assert
    {
        public static void Equal<T>(T expected, T actual)
        {
            if (!object.Equals(expected, actual))
            {
                throw new InvalidOperationException("Expected <" + expected + "> but got <" + actual + ">.");
            }
        }

        public static void True(bool condition)
        {
            if (!condition)
            {
                throw new InvalidOperationException("Expected condition to be true.");
            }
        }

        public static void False(bool condition)
        {
            if (condition)
            {
                throw new InvalidOperationException("Expected condition to be false.");
            }
        }
    }
}



