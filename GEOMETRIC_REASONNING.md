# Geometric Reasoning for Shape and Furniture Recognition in Unity

The Geometry mode analyses individual Unity scene objects using surface normals, oriented bounding boxes, volume-to-bounds ratios and horizontal plane elevations. Room2 uses imported furniture meshes. Dimensions and surface features help classify the objects before the spatial rules answer a question.

---

## 1. The Geometric Reasoning Pipeline

To classify an arbitrary 3D mesh reliably regardless of its orientation or scale in the scene, the geometry is processed through four sequential analytical stages:

### Rotation-Invariant Oriented Bounding Box (2D PCA)
Standard world-space Axis-Aligned Bounding Boxes distort an object's true dimensions whenever the object is rotated off-axis. By running Principal Component Analysis (PCA) on the horizontal $(X, Z)$ vertex distribution, you can compute the covariance matrix of the mesh footprint and derive its primary principal angle. Aligning the bounding volume to this principal axis yields accurate, rotation-invariant measurements for **Width**, **Depth**, and **Height**.

### Normal-Weighted Surface Decomposition
By iterating over the mesh triangles, you can compute individual triangle areas and outward-facing surface normals. Comparing each triangle's normal $\vec{n}$ against the world up-vector $\vec{u}$ allows you to categorize surfaces into distinct functional groups:
* **Upward-facing horizontal surfaces:** $\vec{n} \cdot \vec{u} > 0.85$ (e.g., tabletops, seats, shelves)
* **Downward-facing horizontal surfaces:** $\vec{n} \cdot \vec{u} < -0.85$ (e.g., undersides of tables or overhangs)
* **Vertical surfaces:** $|\vec{n} \cdot \vec{u}| < 0.25$ (e.g., backrests, cabinet walls, table legs)

### Volumetric Fill Ratio (Primitive Recognition)
For closed meshes, the signed tetrahedral volume relative to the bounding box center is calculated as:

$$V = \frac{1}{6} \left| \sum v_0 \cdot (v_1 \times v_2) \right|$$

Dividing this true mesh volume $V$ by the Oriented Bounding Box volume ($W \times H \times D$) produces a dimensionless **Fill Ratio** that distinguishes fundamental geometric primitives:
* **Box / Cuboid:** Fill ratio near $1.0$
* **Cylinder:** Fill ratio near $\frac{\pi}{4} \approx 0.785$ with a roughly square horizontal footprint ($W \approx D$)
* **Sphere:** Fill ratio near $\frac{\pi}{6} \approx 0.524$ with a uniform $1:1:1$ aspect ratio across all three axes

### Elevation Slicing (Furniture Recognition)
Upward-facing horizontal triangle areas are binned into discrete vertical height intervals (for example, $5\text{ cm}$ slices measured upward from the floor plane). Plotting surface area across elevation reveals distinct structural signatures—such as a single elevated horizontal plane for a table versus a mid-height seat plane paired with an asymmetric vertical structure rising behind it for a chair.

---

## 2. Spatial & Furniture Heuristics

Once dimensional bounds, fill ratios and horizontal plane elevations are extracted, rule-based heuristics map those features to object categories. The ranges below illustrate the design. The [recogniser source](TalkToTheRoom/Assets/Scripts/GeometricRecogniser.cs) defines the implemented thresholds.

| Category | Footprint & Aspect Ratio | Elevation & Surface Signature |
| :--- | :--- | :--- |
| **Chair** | Compact footprint ($0.40\text{ m}$ to $0.75\text{ m}$ square) | Dominant horizontal seat plane at $0.40\text{ m}$ to $0.52\text{ m}$; vertical geometry extending above the seat on one side (backrest) up to $0.75\text{ m}$ to $1.10\text{ m}$. |
| **Table / Desk** | Medium to large ($W \ge 0.70\text{ m}$, $D \ge 0.50\text{ m}$) | Single dominant horizontal top plane at $0.70\text{ m}$ to $0.82\text{ m}$ (or $0.35\text{ m}$ to $0.50\text{ m}$ for coffee tables); minimal geometry above the top plane; low volume fill ratio due to open space underneath. |
| **Sofa / Couch** | Elongated ($L \ge 1.40\text{ m}$, $W \approx 0.80\text{ m}$ to $1.10\text{ m}$) | Horizontal seat plane at $0.38\text{ m}$ to $0.50\text{ m}$; continuous vertical backrest running along the longest principal axis up to $0.75\text{ m}$ to $0.95\text{ m}$. |
| **Bed** | Large footprint ($W \ge 1.30\text{ m}$, $L \ge 1.90\text{ m}$) | Large horizontal surface covering $> 65\%$ of the total footprint at $0.45\text{ m}$ to $0.65\text{ m}$ elevation; low overall height-to-length ratio. |
| **Bookshelf / Cabinet** | Tall and shallow ($H \ge 1.20\text{ m}$, $D \le 0.60\text{ m}$) | Multiple stacked horizontal planes separated vertically, enclosed by large vertical side and back planes. |
| **Rug / Floor Mat** | Variable footprint ($> 0.50\text{ m}^2$) | Grounded at floor elevation with negligible vertical height ($H < 0.06\text{ m}$) and high upward-facing surface ratio. |

---

## 3. Scene Integration & Multi-Object Reasoning

### Possible extension: Contextual scene graphs
Individual object classification is the foundation for higher-level spatial reasoning. Once entities in a scene are labeled, you can evaluate spatial relationships between them to infer functional zones:
* **Workspace / Dining Clusters:** Query whether a classified chair's centroid lies within $0.60\text{ m}$ of a table's perimeter and whether its backrest orientation faces away from the table center.
* **Living Room Arrangements:** Detect sofas oriented toward a central coffee table within a $1.50\text{ m}$ radius.

### Possible extension: Continuous AR meshes
When working with raw, unified room scans (such as environment meshes from AR headsets), individual pieces of furniture are often fused with the floor and walls into a single continuous mesh. Before applying the geometric reasoning pipeline:
1. **Plane Subtraction:** Filter out triangles belonging to the global floor plane and vertical room boundary walls.
2. **Connected-Component Clustering:** Group the remaining isolated triangle islands into discrete object candidates so each piece of furniture can be evaluated independently.

### Inspect an object in the Editor

Attach `GeometricRecogniser` to an object with a mesh and select **Analyze Geometry** from the component menu. Select the object in the Scene view to inspect its oriented bounding box and horizontal plane slices.

### Spatial Relationships (Multi-Object Reasoning): 
Once individual objects are labeled, you can build a scene graph by querying spatial proximity between classified entities—for example, checking if a Chair's centroid is within $0.6\text{m}$ of a Table's horizontal perimeter and facing inward (Vector3.Dot(chairForward, toTable) > 0.7f) to infer a dining or workspace cluster.

### AR / Spatial Mesh Usage: 
If working with continuous room scans (such as AR Foundation ARMeshManager or Meta XR MRUK), run connected-component clustering or plane-subtraction first to remove the floor and walls so each piece of furniture is passed into AnalyzeGeometry() as an isolated mesh chunk.

### Run Geometry in Room2

Open [Room2](TalkToTheRoom/Assets/Scenes/Room2.unity) in the Unity Editor, enter Play mode and select **Geometry** in the **Ask the room** panel. Type a spatial question and select **Ask**. The [Geometry panel](TalkToTheRoom/Assets/Scripts/GeometricAskPanel.cs) answers from scene meshes using the user's position and orientation.

For spoken questions on Apple Vision Pro, use [Play to Device](README.md#live-preview-from-unity) and configure [DeepSeek in the macOS Editor](LLM_APPROACH.md#3-how-to-run-it) for shared speech transcription. Geometry computes the spatial answer in Unity. The [7 December usability record](TalkToTheRoom/Results/user-testing/README.md) describes the headset workflow.

## 4. Evaluation in revised Room2

The [revised scene](docs/room2/Room2-overview.jpg) was evaluated with the same 16 questions for Geometry and DeepSeek. Geometry gave 8 fully correct, 1 partial and 7 incorrect answers. It identified the green rug and the clear doorway. In Q06 it identified the cabinet but could not name the bedside table. In Q12 it returned an unidentified object for the object closest to the rug. The [paired results](TalkToTheRoom/Results/room2-revised-2026-11-25/results.json) include both methods' replies and the layout reference answers.
