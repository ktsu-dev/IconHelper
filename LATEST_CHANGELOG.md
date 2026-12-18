## v1.6.4 (patch)

Changes since v1.6.3:

- Remove the stale test that expects "transparent" to parse [patch] (Claude)
- Cover ResolveLinks' fallbacks for link loops and self-nesting links [patch] (Claude)
- Build the console-stream test images with ktsu.Imaging (Claude)
- Merge remote-tracking branch 'origin/main' into fix/158-reject-transparent-color (matt-edmondson)
- Merge main into fix/green-is-008000-169 (matt-edmondson)
- Merge main into fix/167-reject-unbound-arguments (matt-edmondson)
- Merge main into fix/157-symlinked-output (matt-edmondson)
- Merge main into fix/153-padding-overflow (matt-edmondson)
- Merge main into fix/150-diagnostics-to-stderr (matt-edmondson)
- Revert the ImageSharp 3.2.0 bump: it needs a Six Labors license key in CI (matt-edmondson)
- Bump SixLabors.ImageSharp from 3.1.12 to 3.2.0 so restore passes NuGet audit (matt-edmondson)
- Paint --color green as #008000 again, not lime [patch] (matt-edmondson)
- Exit 1 for a stray argument instead of silently dropping it [patch] (Claude)
- Refuse an --output that reaches --input through a symlink [patch] (Claude)
- Reject a fully transparent --color instead of painting icons black [patch] (Claude)
- Reject a padding whose double overflows instead of letting it pass validation [patch] (Claude)
- Write diagnostics to stderr so discarding stdout no longer hides why a run failed [patch] (Claude)

