using Godot;
using System;

namespace Cozytasks.Scripts;

public partial class TimeRow : HBoxContainer
{
	[Export] private SpinBox _hourSpinBox = null!;
	[Export] private SpinBox _minuteSpinBox = null!;
	[Export] private SpinBox _secondSpinBox = null!;
	[Export] private TextureButton _deleteButton = null!;

	// Signal to notify the parent form when this row wants to be deleted
	[Signal]
	public delegate void DeleteRequestedEventHandler(TimeRow row);

	public override void _Ready()
	{
		_deleteButton.Pressed += OnDeletePressed;
	}
	public void Setup(TimeSpan time)
	{
		_hourSpinBox.Value = time.Hours;
		_minuteSpinBox.Value = time.Minutes;
		_secondSpinBox.Value = time.Seconds;
	}
	public void SetDeleteButtonVisible(bool visible)
	{
		_deleteButton.Visible = visible;
		_deleteButton.Disabled = !visible;
	}
	private void OnDeletePressed()
	{
		EmitSignal(SignalName.DeleteRequested, this);
	}
	public TimeSpan GetTimeSpan()
	{
		int hours = (int)_hourSpinBox.Value;
		int minutes = (int)_minuteSpinBox.Value;
		int seconds = (int)_secondSpinBox.Value;
		return new TimeSpan(hours, minutes, seconds);
	}

	public override void _ExitTree()
	{
		_deleteButton.Pressed -= OnDeletePressed;
	}
}
