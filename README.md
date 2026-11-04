# Talk to the Room

COMP6038 Advanced Interfaces group project. The planned application compares multimodal LLM scene understanding with object detection and geometric reasoning for spatial questions.

The target experience is a fully immersive **virtual room on Apple Vision Pro**, where the user can turn their head to look around. The repository currently contains the Unity Universal 3D starter scene with initial visionOS configuration, an AR Session, and camera head-tracking input bindings. Spatial question answering and model services are still to be developed. Simulator and physical-headset builds have not yet been verified.

## 1. Install the tools

| Tool | Version or setup | Required for |
| --- | --- | --- |
| [GitHub Desktop](https://desktop.github.com/) | Sign in with your own GitHub account that has access to this repository | Downloading and sharing work |
| [Unity Hub](https://unity.com/download) | Sign in with your own Unity account and activate an appropriate Editor licence | Installing and opening Unity |
| [Unity Editor](https://unity.com/releases/editor/whats-new/6000.6.2f1) | **6000.6.2f1** | All members opening the project |
| [Visual Studio Code](https://code.visualstudio.com/) | Install the **Unity** extension published by Microsoft (`visualstudiotoolsforunity.vstuc`) | Members editing C# scripts |

Install the exact Editor version through Unity Hub. If it is not listed, use the linked release page and choose its Unity Hub installation option. On Apple Silicon Macs, select the Apple Silicon Editor; on Windows, use the Windows Editor. Keep any additional software versions requested by the team consistent.

For daily development, members can use Windows or macOS and run the scene inside the Editor. Use the school's approved Unity licence with the Pro permissions confirmed for this coursework. The visionOS immersive packages require an appropriate licence; report any activation or package-licence errors to the group. No Python environment, model download, or API key is needed for the starter-scene check.

Yang's Apple Silicon Mac is the build and headset-testing machine. It has the Unity visionOS Build Support module, Xcode 27.2, and visionOS 27.2 SDK and Simulator runtime installed. Windows members can develop shared scenes, assets, UI, and ordinary C# logic; Xcode and the Apple visionOS Simulator run on the Mac. See [Unity's visionOS requirements](https://docs.unity.com/en-us/engine/6000.6/manual/platform-specific/vision-os).

The project version is recorded in [ProjectVersion.txt](TalkToTheRoom/ProjectSettings/ProjectVersion.txt). Unity packages are recorded in [manifest.json](TalkToTheRoom/Packages/manifest.json) and [packages-lock.json](TalkToTheRoom/Packages/packages-lock.json). Unity restores these packages when the project opens. Do not upgrade the Editor or packages independently; agree changes with the team first.

## 2. Clone the shared repository

1. Accept the repository invitation using your own GitHub account.
2. In GitHub Desktop, select **File > Clone Repository > URL**.
3. Paste the repository URL below.
4. Choose a local folder outside a cloud-synchronised folder such as OneDrive or iCloud Drive, then select **Clone**.
5. Start on **main**. Before editing the project, follow the handover and update steps in section 6.

```text
https://github.com/LewisLiu-coder/comp6038-advanced-interfaces-coursework.git
```

In **Repository > Repository Settings > Git Config**, select **Use a local Git config**. Enter your own name and an email associated with your GitHub account. This makes your contributions identifiable. See [GitHub's configuration guide](https://docs.github.com/en/desktop/configuring-and-customizing-github-desktop/configuring-git-for-github-desktop).

## 3. Open the Unity project

1. Open Unity Hub and select **Projects > Add > Add project from disk**.
2. Inside your cloned repository, select the **TalkToTheRoom** folder.
3. Confirm that the project uses **6000.6.2f1**, then open it.
4. Wait for package downloads, asset import, and script compilation to finish. The first opening can take several minutes.

The folder to select contains **Assets**, **Packages**, and **ProjectSettings**:

```text
comp6038-advanced-interfaces-coursework/
  README.md
  .gitignore
  .gitattributes
  TalkToTheRoom/                  <-- Select this folder in Unity Hub
    Assets/
    Packages/
    ProjectSettings/
```

Add this existing project rather than creating another project from a template. Unity generates local folders such as `Library` and `Temp` automatically; they are excluded from Git. See [Unity's guide to adding projects from disk](https://docs.unity.com/en-us/hub/project-manage).

## 4. Check that the starter scene runs

1. Open **File > Build Profiles**. For a desktop check, use a **Windows** desktop profile on Windows or a **macOS** desktop profile on Mac. If one is not listed, select **Add Build Profile**, choose your desktop platform, add the profile, and select **Switch Profile**. Allow any asset reimport to finish.
2. In Unity's Project window, open **Assets > Scenes > SampleScene**.
3. Open **Window > General > Console** and check for red errors after import completes.
4. Press **Play**, confirm that Play mode starts and the Game view renders, then press Play again to stop.
5. Check GitHub Desktop and inspect any changes before committing. A new build profile can create a profile asset and `.meta` files; review those separately from changes to scenes, packages, or shared settings.

The scene is still the Universal 3D starter scene with XR preparation. It does not yet contain a furnished room or a question-answering interface. Ordinary desktop Play mode checks scene loading and compilation; it does not demonstrate Vision Pro head tracking. Keyboard/mouse camera controls have not been added yet.

All members previously reported that the original starter scene opened and ran. **After pulling the new XR configuration, a Windows member must repeat this check** before the team treats the updated setup as verified on Windows. Report the operating system, Editor version, whether Play mode works, any Console errors, and unexpected changed files. Keep the shared XR packages installed; discuss package or shared-setting changes with the group.

## 5. Set up the C# editor

Members writing C# can use Visual Studio Code with Microsoft's **Unity** extension. Installing this extension also installs its required extensions, including C# Dev Kit.

In Unity, open **Unity > Settings/Preferences** on macOS or **Edit > Preferences** on Windows. Under **External Tools**, choose **Visual Studio Code** as the external script editor. Open a C# script from Unity to check the connection. Follow [Microsoft's Unity setup guide](https://code.visualstudio.com/docs/other/unity) if additional .NET components are requested.

## 6. Work in turns on main

During the initial project-building stage, work directly on **main** and hand the project from one member to the next. **One person at a time edits and uploads the shared repository**, including scenes, scripts, documentation, and project settings. Others can prepare research, designs, and test cases alongside this work.

This is our current workflow. Task branches and pull requests can be introduced later if the team agrees to develop modules in parallel.

**Before starting your turn**

1. Tell the group what you plan to work on. Confirm that the previous person has finished, pushed their changes, and handed the project over to you.
2. Save your work and close Unity before updating the project. If you have uncommitted changes from an earlier session, discuss them with the group before switching versions or discarding anything.
3. In GitHub Desktop, select the shared repository and confirm that **Current Branch** is **main**.
4. Click **Fetch origin**, then **Pull origin** if it appears. Wait for the update to finish.
5. Open **TalkToTheRoom** in Unity and continue from the latest shared version.

**Before finishing your turn**

1. Stop Play mode and save your scenes and scripts. Test the affected scene or function and check the Console for errors.
2. In GitHub Desktop, review the changed files. Enter a clear summary, such as `Add basic room layout and camera`.
3. Click **Commit to main**, then **Push origin**. Wait for the upload to finish successfully.
4. Send the group a handover message stating what is complete, what you tested, what remains or is broken, and who will continue next.

**Commit saves a version on your own computer. Push uploads it for the group.** Keep your turn until the upload succeeds and the handover is agreed. The next person then follows the starting steps above. A partly completed task can be handed over, provided its current state and remaining work are clear.

Example handover:

> I have pushed the latest changes to main. The floor, walls, and camera are complete, and the scene runs without red Console errors. Furniture placement is still unfinished. Amin will continue next and should pull main before opening Unity.

**Daily workflow: Agree the handover > Pull main > Develop > Save and test > Commit > Push > Update the group.**

Move and rename assets inside Unity so their `.meta` files stay linked. Commit relevant `.meta` files together with their assets. Review changes to packages and project settings with the team.

The repository's `.gitignore` excludes local caches, build output, and `.env` files. Its `.gitattributes` keeps text line endings consistent across operating systems. Keep API keys and personal credentials out of commits. Large model assets and Git LFS setup should be agreed before those assets are added.

## 7. visionOS configuration and testing status

The current shared configuration is:

| Setting | Saved value |
| --- | --- |
| XR Plug-in Management | **4.7.0** |
| Apple visionOS XR Plugin | **3.2.2** |
| visionOS build profile | [visionOS.asset](<TalkToTheRoom/Assets/Settings/Build Profiles/visionOS.asset>) |
| App Mode | **Metal Rendering with Compositor Services** |
| Metal Immersion Style | **Full** |
| Minimum visionOS version | **2.0** |
| Scene | **SampleScene**, including an **AR Session** |
| Camera component | **Tracked Pose Driver (Input System)** |
| Tracking Type | **Rotation And Position** |
| Update Type | **Update And Before Render** |
| Ignore Tracking State | **Off** |

The camera uses inline **Value** actions with these bindings:

| Input | Control type | Binding |
| --- | --- | --- |
| Position Input | Vector3 | `<XRHMD>/devicePosition` |
| Rotation Input | Quaternion | `<XRHMD>/deviceRotation` |
| Tracking State Input | Integer | `<XRHMD>/trackingState` |

When testing visionOS on the Mac, select the shared **visionOS** profile in Build Profiles. The committed profile currently selects **Device SDK** for a physical headset; a simulator build needs **Simulator SDK**. These are different build targets, so select the appropriate SDK before exporting to Xcode. Coordinate shared configuration changes through the handover process.

Before a visionOS build, review **Project Settings > XR Plug-in Management > Project Validation** and keep **Ignore build errors** unchecked. The current virtual-room scope does not use real-world plane, mesh, or image sensing, so the World Sensing Usage Description can remain empty. Its warning can be left unresolved while those features are unused. Recheck validation when changing XR settings or scenes.

The installed visionOS 27.2 SDK is the Mac's development component version. The app's configured minimum is visionOS 2.0; compatibility also depends on the Unity plug-in, APIs used, and the school's actual headset system. Confirm the headset's visionOS version and validate the build on it.

Remaining verification:

- Repeat the desktop Play-mode check on Windows after the XR update.
- Build a small visible test scene for the visionOS Simulator and check simulated head movement.
- Configure signing and device access, then install and test on the school's Vision Pro.
- Test head movement, interaction, rendering, and model-service connectivity on the physical headset as those features are added.

## Troubleshooting

| Problem | What to check |
| --- | --- |
| Repository not found or access denied | Confirm the invitation was accepted and GitHub Desktop is signed in with the invited account. |
| Unity Hub cannot recognise the project | Select the nested `TalkToTheRoom` folder containing `Assets`, `Packages`, and `ProjectSettings`. |
| Editor version mismatch | Install **6000.6.2f1** through Hub instead of upgrading the shared project. |
| Package downloads fail | Check the internet connection and the first Package Manager or Console error. Share the error with the team before changing package versions. |
| Scene has pink materials | Confirm the correct Editor version and that package restoration completed, including the Universal Render Pipeline package. |
| Many unexpected files appear in GitHub Desktop | Confirm you are using the shared repository and its `.gitignore`. Inspect the file list before committing. |
| Push is rejected or a merge conflict appears | Pause the handover and coordinate with the previous editor. Ask for help resolving the changes; do not force-push or discard someone else's work. |
| Play mode is blocked | Read the first red Console error. Share its full message and your Editor version with the team. |
| A Windows member sees an unavailable visionOS build target | Select a Windows desktop profile for ordinary Editor development. visionOS export and Xcode testing are handled on the Mac. |
| Turning your head does not move the camera in desktop Play mode | The saved bindings need XR head-pose input. Verify tracking in the visionOS Simulator or on the headset. |
| A Unity licence or XR-package entitlement error appears | Confirm the signed-in account and school-assigned licence, then contact the course's licence administrator if the error remains. |

This guide covers the shared development environment and initial visionOS preparation. Backend, model, API, and deployment instructions will be extended as implementation and testing are completed.
