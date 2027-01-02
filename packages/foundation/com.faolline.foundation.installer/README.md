# Faolline Tools Installer

Install this package, open **Window ▸ Faolline ▸ Faolline Tools**, tick the tools you want and click **Apply**:
everything they depend on is added with them. It needs nothing else.

Packages are added from the repository and the tag of the installer. **Apply** does not touch what is
installed: a package on another tag, branch or commit is named on its row. To upgrade, change the installer's tag and
click **Align All**. Without `#tag` in its URL, the others are pinned to the installer's commit. An installer that was not added
by git URL adds nothing.

The offered list is in `Editor/FaollineModules.json`.
