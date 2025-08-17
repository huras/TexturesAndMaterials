# Unit Selection and Movement System

This system allows you to select one or multiple units and command them to move to locations on the terrain using right-click commands.

## Components

### 1. UnitSelectionManager
- **Purpose**: Manages unit selection, deselection, and movement commands
- **Features**:
  - Left-click to select individual units
  - Shift+click for multi-selection
  - Drag selection box for multiple units
  - Right-click to command selected units to move
  - Escape key to deselect all units

### 2. UnitMovement
- **Purpose**: Handles individual unit movement and pathfinding
- **Features**:
  - NavMesh-based pathfinding
  - Multiple formation types (Circle, Square, Line, Wedge)
  - Configurable movement speed and stopping distance
  - Formation spacing control

### 3. WorkerUnit (Updated)
- **Purpose**: Main unit class with integrated movement capabilities
- **Features**:
  - Health system (existing)
  - Movement integration
  - Automatic component setup

### 4. UnitSelectionUI
- **Purpose**: Provides UI controls for formation and unit management
- **Features**:
  - Shows selected unit count
  - Formation type selection buttons
  - Formation spacing slider
  - Auto-hides when no units selected

## Setup Instructions

### 1. Scene Setup
1. **Create an empty GameObject** and name it "UnitSelectionManager"
2. **Add the UnitSelectionManager script** to this GameObject
3. **Configure the layer masks**:
   - `Unit Layer Mask`: Set to the layer your units are on
   - `Terrain Layer Mask`: Set to the layer your terrain is on

### 2. Unit Setup
1. **Ensure your units have**:
   - `WorkerUnit` component
   - `NavMeshAgent` component (will be auto-added)
   - `UnitMovement` component (will be auto-added)
   - Collider for selection detection

2. **Enable movement** in the WorkerUnit inspector:
   - Check "Enable Movement"
   - Set "Movement Speed" as desired

### 3. NavMesh Setup
1. **Bake a NavMesh** for your terrain:
   - Select your terrain objects
   - Window → AI → Navigation
   - Click "Bake" in the Navigation window

### 4. UI Setup (Optional)
1. **Create an empty GameObject** and name it "UnitSelectionUI"
2. **Add the UnitSelectionUI script** to this GameObject
3. The UI will be created automatically

## Usage

### Basic Selection
- **Single Select**: Left-click on a unit
- **Multi-Select**: Hold Shift and left-click additional units
- **Deselect**: Click on empty space or press Escape
- **Drag Selection**: Click and drag to create a selection box

### Movement Commands
- **Move Units**: Right-click on terrain to command selected units to move
- **Formation Movement**: Units will automatically arrange in the selected formation
- **Stop Movement**: Select units and press Escape

### Formation Control
- **Change Formation**: Use the UI buttons (Circle, Square, Line, Wedge)
- **Adjust Spacing**: Use the spacing slider in the UI
- **Formation Types**:
  - **Circle**: Units arrange in a circle around the target
  - **Square**: Units arrange in a grid formation
  - **Line**: Units arrange in a horizontal line
  - **Wedge**: Units arrange in a V-formation

## Controls Summary

| Action | Input |
|--------|-------|
| Select Unit | Left Click |
| Multi-Select | Shift + Left Click |
| Deselect All | Escape |
| Move Units | Right Click on Terrain |
| Drag Selection | Click + Drag |
| Test Movement | T Key (in Play mode) |

## Configuration

### UnitSelectionManager Settings
- **Selection Color**: Color for selected unit highlighting
- **Selection Outline Width**: Thickness of selection outline
- **Movement Speed**: Default movement speed for units
- **Stopping Distance**: How close units get to target
- **Formation Spacing**: Default spacing between units

### UnitMovement Settings
- **Movement Speed**: Individual unit movement speed
- **Rotation Speed**: How fast units turn
- **Stopping Distance**: Individual stopping distance
- **Formation Type**: Default formation for the unit
- **Formation Spacing**: Individual formation spacing

## Troubleshooting

### Units Not Moving
1. Check if NavMesh is baked
2. Ensure units have NavMeshAgent component
3. Verify terrain layer mask is correct
4. Check if movement is enabled in WorkerUnit

### Selection Not Working
1. Verify unit layer mask is correct
2. Ensure units have colliders
3. Check if UnitSelectionManager is in the scene

### Formation Issues
1. Verify formation spacing is not too small
2. Check if units have enough space to form
3. Ensure all selected units have UnitMovement components

## Performance Notes

- The system automatically manages component creation
- Selection highlighting uses material instances
- Formation calculations are optimized for small groups
- Consider limiting maximum selected units for large scenes

## Extending the System

### Adding New Formation Types
1. Add new enum value to `UnitMovement.FormationType`
2. Implement calculation method in `UnitMovement`
3. Add UI button in `UnitSelectionUI`

### Custom Movement Behaviors
1. Extend `UnitMovement` class
2. Override movement methods
3. Add custom pathfinding logic

### Additional Selection Features
1. Extend `UnitSelectionManager`
2. Add new selection modes
3. Implement group commands
