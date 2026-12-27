# Research: Voice memory

- **Release call**: `AudioClip.UnloadAudioData`. `Resources.UnloadUnusedAssets` freed nothing on the phone.
- **When**: end of the whole dialogue (`OnEnded`, `OnStuck`, teardown). Sub-dialogues do not raise them.
- **Shared voices**: a static count per clip; unloaded when no controller holds it. Cleared when play starts, for
  projects without domain reload.
- **Replay**: the controller asks for the data again if the clip is unloaded before playing it.
- **Detecting the costly case**: an asset entry that references its asset directly, holding a sound whose import
  preloads it and does not stream. Other content sources store a path or an address, not the asset.
- **First play with preload off** (FR-009): 30 voices of 3.8 s, IL2CPP, same phone, three runs: loading and starting
  took 18 ms (median), 27 ms at most, on the main thread. No loading ahead of time for now.
- **Size estimate**: samples × channels × 2 bytes for sounds decompressed on load; sounds kept compressed are counted
  apart, their loaded size not being readable.
