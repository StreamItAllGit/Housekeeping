// @module: Housekeeping.Tests/MediaTranscoderPathBuilderTests
// @purpose: Regression tests preventing recursive (Original) retention when {edition-*} tags appear before the master marker or in parent directories.
// @depends-on: System.IO, Xunit, Housekeeping.Services.Modules
// @exports: MediaTranscoderPathBuilderTests
using System.IO;
using Housekeeping.Services.Modules;
using Xunit;

namespace Housekeeping.Tests
{
    public sealed class MediaTranscoderPathBuilderTests
    {
        [Fact]
        public void BuildOutputTierFilePath_CanonicalEditionAfterOriginal_StripsOriginalAndKeepsEdition()
        {
            var src = new FileInfo(
                @"F:\Media\TV Shows\Friends (1994)\Season 01\Friends (1994) - S01E01\Commentary\Friends (1994) - S01E01 - The Pilot - DVD (Original) {edition-Commentary}.mkv");

            string result = MediaTranscoderModule.BuildOutputTierFilePath(src, "DVD", "(Original)", "144p");

            Assert.Equal(
                @"F:\Media\TV Shows\Friends (1994)\Season 01\Friends (1994) - S01E01\Commentary\Friends (1994) - S01E01 - The Pilot - DVD (144p) {edition-Commentary}.mkv",
                result);
            Assert.DoesNotContain("(Original)", Path.GetFileName(result));
            Assert.True(MediaTranscoderModule.IsSafeTranscodeOutputPath(src, result, "(Original)", out _));
        }

        [Fact]
        public void BuildOutputTierFilePath_LegacyEditionBeforeOriginal_NeverDuplicatesEditionOrRetainsOriginal()
        {
            var src = new FileInfo(
                @"F:\Media\TV Shows\Friends (1994)\Season 01\Friends (1994) - S01E01 - The Pilot (Commentary Edition)\Friends (1994) - S01E01 - The Pilot {edition-Commentary} - DVD (Original).mkv");

            string result = MediaTranscoderModule.BuildOutputTierFilePath(src, "DVD", "(Original)", "144p");

            Assert.Equal(
                @"F:\Media\TV Shows\Friends (1994)\Season 01\Friends (1994) - S01E01 - The Pilot (Commentary Edition)\Friends (1994) - S01E01 - The Pilot {edition-Commentary} - DVD (144p).mkv",
                result);
            Assert.DoesNotContain("(Original)", Path.GetFileName(result));
            Assert.DoesNotContain("DVD (Original)", result);
            Assert.True(MediaTranscoderModule.IsSafeTranscodeOutputPath(src, result, "(Original)", out _));
        }

        [Fact]
        public void BuildOutputTierFilePath_CurlyBraceInParentDirectory_OperatesOnFileNameOnly()
        {
            var src = new FileInfo(@"F:\Media\Movies\Cut {Special}\Title (2024) - BR (Original).mkv");

            string result = MediaTranscoderModule.BuildOutputTierFilePath(src, "BR", "(Original)", "480p");

            Assert.Equal(@"F:\Media\Movies\Cut {Special}\Title (2024) - BR (480p).mkv", result);
            Assert.DoesNotContain("(Original)", Path.GetFileName(result));
            Assert.True(MediaTranscoderModule.IsSafeTranscodeOutputPath(src, result, "(Original)", out _));
        }

        [Fact]
        public void BuildOutputTierFilePath_MultipartSuffix_PreservesPartTagAndStripsOriginal()
        {
            var src = new FileInfo(@"F:\Media\Movies\Epic (2003)\UHD, Extended\Epic (2003) - UHD (Original) {edition-UHD} pt1.mkv");

            string result = MediaTranscoderModule.BuildOutputTierFilePath(src, "UHD", "(Original)", "1080p");

            Assert.Equal(@"F:\Media\Movies\Epic (2003)\UHD, Extended\Epic (2003) - UHD (1080p) {edition-UHD} pt1.mkv", result);
            Assert.DoesNotContain("(Original)", Path.GetFileName(result));
            Assert.True(MediaTranscoderModule.IsSafeTranscodeOutputPath(src, result, "(Original)", out _));
        }

        [Fact]
        public void BuildLanguageEditionPath_EditionBeforeOrAfterOriginalAndBraceInFolder_NeverRetainsOriginal()
        {
            var afterSrc = new FileInfo(
                @"F:\Media\TV Shows\Cut {Special}\Show (2020) - S01E01 - DVD (Original) {edition-DVD}.mkv");
            string afterResult = MediaTranscoderModule.BuildLanguageEditionPath(afterSrc, "DVD", "(Original)", "480p", "Japanese", "jpn");

            Assert.Equal(
                @"F:\Media\Japanese TV Shows\Cut {Special}\Show (2020) - S01E01 - DVD (480p) {edition-DVD, DVD - jpn}.mkv",
                afterResult);
            Assert.DoesNotContain("(Original)", Path.GetFileName(afterResult));

            var beforeSrc = new FileInfo(
                @"F:\Media\TV Shows\Friends (1994)\Friends (1994) - S01E01 {edition-Commentary} - DVD (Original).mkv");
            string beforeResult = MediaTranscoderModule.BuildLanguageEditionPath(beforeSrc, "DVD", "(Original)", "480p", "Japanese", "jpn");

            Assert.Equal(
                @"F:\Media\Japanese TV Shows\Friends (1994)\Friends (1994) - S01E01 {edition-Commentary, DVD - jpn} - DVD (480p).mkv",
                beforeResult);
            Assert.DoesNotContain("(Original)", Path.GetFileName(beforeResult));

            var plainSrc = new FileInfo(@"F:\Media\Movies\Cut {Special}\Title (2024) - BR (Original) pt1.mkv");
            string plainResult = MediaTranscoderModule.BuildLanguageEditionPath(plainSrc, "BR", "(Original)", "480p", "Japanese", "jpn");

            Assert.Equal(@"F:\Media\Japanese Movies\Cut {Special}\Title (2024) - BR (480p) pt1 {edition-BR - jpn}.mkv", plainResult);
            Assert.DoesNotContain("(Original)", Path.GetFileName(plainResult));
        }

        [Fact]
        public void IsSafeTranscodeOutputPath_RejectsRetainedMasterTagOrIdenticalName()
        {
            var src = new FileInfo(@"F:\Media\Movies\Title - BR (Original).mkv");

            Assert.False(MediaTranscoderModule.IsSafeTranscodeOutputPath(
                src, @"F:\Media\Movies\Title - BR (480p) {edition-X} - BR (Original).mkv", "(Original)", out string reason1));
            Assert.Contains("master tag", reason1);

            Assert.False(MediaTranscoderModule.IsSafeTranscodeOutputPath(
                src, src.FullName, "(Original)", out string reason2));
            Assert.Contains("matches source", reason2);
        }
    }
}
