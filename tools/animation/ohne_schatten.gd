extends Node3D
# Ego-Arme wie im Spiel: werfen keinen Schatten auf sich selbst (Viewmodel)
func _ready():
	_aus(self)
func _aus(n):
	if n is GeometryInstance3D:
		n.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	for c in n.get_children():
		_aus(c)
