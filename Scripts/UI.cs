using Godot;
using System;
namespace Cozytasks.Scripts;
public partial class UI : CanvasLayer
{
	[Export] private BaseButton _openTasksButton = null!;
	[Export] private Control _taskDrawer = null!;
	[Export] private BaseButton _openFurnitureButton = null!;
	[Export] private FurnitureCatalogUI _furnitureDrawer = null!;
	[Export] private BaseButton _openCalendarButton = null!;
	[Export] private CalendarViewController _calendarDrawer = null!;
	[Signal] public delegate void FurnitureSelectedEventHandler(string id);
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		_openTasksButton.Pressed += OnTasksPressed;
		_openFurnitureButton.Pressed += OnFurniturePressed;
		_openCalendarButton.Pressed += OnCalendarPressed;
		_furnitureDrawer.FurnitureSelected += OnFurnitureSelected;
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
	private void SetPanelOpen(Control panel, bool open)
	{
		panel.Visible = open;
		panel.MouseFilter = open
			? Control.MouseFilterEnum.Stop
			: Control.MouseFilterEnum.Ignore;
	}
	private void OnTasksPressed()
	{
		SetPanelOpen(_taskDrawer, !_taskDrawer.Visible);
	}
	private void OnFurniturePressed()
	{
		SetPanelOpen(_furnitureDrawer, !_furnitureDrawer.Visible);
	}
	private void OnCalendarPressed()
	{
		SetPanelOpen(_calendarDrawer, !_calendarDrawer.Visible);
	}
	private void OnFurnitureSelected(string id)
	{
		EmitSignal(SignalName.FurnitureSelected, id);
	}
	
	public override void _ExitTree()
	{
		_openTasksButton.Pressed -= OnTasksPressed;
		_openFurnitureButton.Pressed -= OnFurniturePressed;
		_furnitureDrawer.FurnitureSelected -= OnFurnitureSelected;
	}
}
