# Processing Scene Output Display Enhancement

## Overview
Enhanced the ProcessingScene to show comprehensive processing results with detailed output information, replacing the simple preview panel with a full results display.

## Changes Made

### 1. New Fields Added
```csharp
private Stage1ProcessResult _lastProcessingResult;
private Table _outputPanel;
private Label _outcomeLabel;
private Table _primaryOutputPanel;
private Table _wasteOutputPanel;
private Table _byproductOutputPanel;
private Label _warningMessagesLabel;
private Label _metricsLabel;
```

### 2. Reusable Material Display Component
Created `CreateMaterialDisplayPanel(MaterialInstance material, string title, Skin skin = null)`:
- Displays material icon from atlas
- Shows material name from definition
- Shows quantity, purity, and state
- Highlights warped materials in purple
- Compact layout suitable for multiple outputs
- Returns "None" label if material is null

### 3. Comprehensive Output Panel
Replaced simple preview with detailed results display showing:

#### Outcome Section
- **Process Outcome** displayed at top with color coding:
  - `Success` → Lime Green
  - `Destabilised` → Purple
  - `Catastrophic` → Red
  - `FailedInputPreserved` → Orange
  - `FailedInputRuined` → Dark Red

#### Output Materials
Three material display panels showing:
1. **PRIMARY OUTPUT** - Main result of processing
2. **WASTE** - Waste byproduct
3. **BYPRODUCT** - Additional outputs

Each panel shows:
- Material icon
- Material name
- Quantity
- Purity
- State (Solid/Liquid/Granular/etc.)
- Warped severity (if applicable)

#### Warning Messages Section
- Displays any warnings from the processing system
- Orange text color for visibility
- Text wrapping enabled

#### Metrics Section
Displays all `ProcessingMetrics`:
- Quality Factor
- Yield Factor
- Actual Heat (°C)
- Destabilisation Risk (%)
- Catastrophic Risk (%)
- Magic Benefit Applied
- Modifiers Affected (count)
- Variance Roll

### 4. Updated ShowProcessingResult Method
Now populates the comprehensive UI instead of just logging:
- Sets outcome text and color
- Rebuilds output panel with three material displays
- Updates warning messages
- Updates metrics display
- Maintains debug logging

## UI Layout

### Right Panel Structure
```
┌─────────────────────────────┐
│  PROCESSING RESULTS         │
├─────────────────────────────┤
│  [OUTCOME TEXT]             │  ← Color-coded by result
├─────────────────────────────┤
│  ┌─ PRIMARY OUTPUT ────┐    │
│  │ [Icon] Name         │    │
│  │        Qty: X       │    │
│  │        Purity: X%   │    │
│  │        State        │    │
│  └─────────────────────┘    │
├─────────────────────────────┤
│  ┌─ WASTE ────────────┐     │
│  │ [Icon] Name        │     │
│  │        ...         │     │
│  └────────────────────┘     │
├─────────────────────────────┤
│  ┌─ BYPRODUCT ────────┐     │
│  │ [Icon] Name        │     │
│  │        ...         │     │
│  └────────────────────┘     │
├─────────────────────────────┤
│  WARNINGS:                  │
│  [Warning messages]         │
├─────────────────────────────┤
│  METRICS:                   │
│  Quality Factor: X.XXX      │
│  Yield Factor: X.XXX        │
│  Actual Heat: XXX°C         │
│  Destab Risk: XX.X%         │
│  Catastrophic Risk: X.XX%   │
│  Magic Benefit: X.XX        │
│  Modifiers Affected: X      │
│  Variance Roll: X.XXX       │
└─────────────────────────────┘
```

## Benefits
1. **Complete Transparency** - Users see all processing results immediately
2. **Visual Feedback** - Color-coded outcomes and material panels
3. **Detailed Metrics** - Full visibility into processing calculations
4. **Multiple Outputs** - Shows primary, waste, and byproduct clearly
5. **Warnings Display** - Important messages shown prominently
6. **Reusable Component** - Material display panel can be used elsewhere

## Testing Considerations
- Test with successful processing (normal output)
- Test with destabilization (warped materials)
- Test with catastrophic failure (no output)
- Test with warnings present
- Test with null outputs (waste/byproduct may not always be produced)
- Verify icon loading for different materials
- Verify text wrapping for long warning messages
- Verify metrics display formatting

## Future Enhancements
- Add animation when results appear
- Add tooltip hover for detailed property breakdowns
- Add ability to click material panels to inspect further
- Add visual effects for catastrophic failures
- Add sound effects for different outcomes
- Store processing history for comparison
