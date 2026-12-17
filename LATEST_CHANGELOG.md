## v1.6.0 (minor)

Changes since v1.5.0:

- Drop the ImageSharp tags from TAGS.md [patch] (Claude)
- Regenerate gold masters for the ktsu.Imaging resampler (matt-edmondson)
- Use Path.Join for test file paths the PR touched (Claude)
- Replace ImageSharp with ktsu.Imaging [minor] (Claude)
- Cover Execute's validation branch and make Run a one-line wrapper (Claude)
- Use Path.Join in the new Execute tests, as the code-quality check asks (Claude)
- Exit 1 for an output folder that can't be created instead of crashing [patch] (Claude)
- Suppress the unpatched ImageSharp 3.1.12 advisories so restore passes (matt-edmondson)
- Use Path.Join for the metadata test's fixture paths [patch] (Claude)
- Skip Finder and Explorer metadata files instead of counting them as failed [patch] (Claude)
- Accept padding that leaves one pixel of content on odd and tiny sizes [patch] (Claude)
- Use Path.Join for the collision test's input paths (Claude)
- Report inputs that share an output name, and reject --output equal to --input [patch] (Claude)
- Reduce an animated input to its first frame [patch] (Claude)
- Move CI onto the shared ci-shared.yml pipeline (Claude)
- Reject a negative padding and a non-positive size [patch] (Claude)
- Skip generated icons by file name, not by full path [patch] (Claude)
- Clamp padding to the canvas the artwork actually gets [patch] (Claude)
- Gate Dependabot auto-merge on CI actually being green (Claude)

