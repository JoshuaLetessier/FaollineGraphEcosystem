# Manual check

1. A project with direct references and voices left on the default import: the *Voices* list of a dialogue shows the
   warning; a build logs it.
2. Turn *Preload Audio Data* off on the voices: no warning.
3. Play a dialogue to its end with a `DialogueDriver` that has a voice source: in the Memory Profiler, its voices are
   unloaded. Start it again: the voices are heard.
4. Untick *Release Voices At End* on the driver: they stay loaded.
