# Talk to the Room

COMP6038 Advanced Interfaces group project. The prototype compares DeepSeek's image-based answers with Geometry answers from Unity scene meshes.

Talk to the Room is a Unity project for Apple Vision Pro. The visionOS build opens Room2, a virtual room with a spatial question panel. The project supports native Xcode builds and live Room2 previews with Unity Play to Device.

### Revised Room2

![Overview of the revised Room2 scene](docs/room2/Room2-overview.jpg)

The revised layout is used for the 16-question DeepSeek and Geometry comparison on 25 November 2026. The [front view](docs/room2/Room2-front.jpg) and [rear view](docs/room2/Room2-rear.jpg) show the scene as it appears in Unity. The [evaluation files](TalkToTheRoom/Results/README.md) include the exact model inputs, reference answers, actual replies and grades.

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

## 7. Run Room2 on visionOS

Use Unity **6000.6.2f1** with **visionOS Build Support** on an Apple silicon Mac. The project uses **Apple visionOS XR Plugin 3.3.1** and **PolySpatial 3.3.1**. The shared [visionOS build profile](<TalkToTheRoom/Assets/Settings/Build Profiles/visionOS.asset>) opens **Room2**. Enable the Apple visionOS loader under **Project Settings > XR Plug-in Management** and review **Project Validation** before making a build.

### Native build through Xcode

1. In Unity, select and switch to **File > Build Profiles > visionOS**.
2. Choose **Tools > Talk to the Room > Vision Pro > Xcode (Metal)** to select **Metal Rendering with Compositor Services** and **Device SDK**. The project uses **Full** immersion and a minimum deployment target of **visionOS 2.0**.
3. Build to a local folder outside this repository. Open the exported **Unity-VisionOS.xcodeproj** in Xcode.
4. Pair or connect the physical headset in **Xcode > Open Developer Tool > Device Hub** and enable **Developer Mode** if prompted.
5. In **Signing & Capabilities**, choose the Apple development team you can use for the device. Set a unique bundle identifier if Xcode requests one. Select the physical headset as the run destination, then press **Run**.

Both SDKs can be selected in Unity's **Player Settings > Other Settings > Configuration > Target SDK**. The native device export compiled with Xcode 27.2 without signing. The Metal simulator export on Unity 6000.6.2f1 needed Unity's upstream [single-view XR change](https://github.com/Unity-Technologies/Graphics/commit/e8fec7fb70823d766ee18638b702a2a195da1ec2) to render Room2. The simulator change was applied to a local build.

### Live preview from Unity

1. Select the **visionOS** build profile and open **Room2** from `Assets/Scenes`.
2. On the headset, open **Play to Device Host 3.3.1**. The Host version must match the project's PolySpatial version. Use Unity's [Host distribution instructions](https://docs.unity3d.com/Packages/com.unity.polyspatial.visionos@3.3/manual/PlayToDevice.html) or the [3.3.1 simulator download](https://drive.google.com/file/d/1fHvdJdc9Nve8YIW4zPLPcgHgjDVPo-Li/view). The simulator app is installed with `xcrun simctl install booted /path/to/PlayToDeviceHost.app`.
3. In Unity, choose **Tools > Talk to the Room > Vision Pro > Play to Device**. This selects **RealityKit with PolySpatial** and opens **Window > Play To Device > Play To Device**.
4. Select the Host in **Available Connections**, set **Connect on Play** to **Enabled**, then press **Play**. If discovery fails, use **Advanced Settings > Direct Connection** with the IP and port shown by the Host. For a Host running in the simulator on the same Mac, use `127.0.0.1:9876`.
5. Stop Play before switching workflows. Select **Xcode (Metal)** again before exporting the native build or committing shared XR settings. The selected Host and **Connect on Play** are local Unity preferences.

On 25 November 2026, Play to Device Host 3.3.1 displayed the revised Room2 and a Geometry answer in the visionOS 27.2 simulator. The team also tested the full Room2 question set on a physical Apple Vision Pro and verified the voice workflow from asking a question aloud to hearing the spoken answer. DeepSeek voice input and spoken replies run in the macOS Unity Editor.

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
