// The lost town (D80, D93): once Core says the town is lost, the map is drawn desaturated and darker. A full-screen
// rect over the world layer reads what is already drawn (screen texture) – no per-sprite change. Effects sit in a
// layer above it and keep their colour, so fire still glows over a grey town; the emote balloons up there take the
// same shade as a modulate (Main), so they do not shine white over it.
shader_type canvas_item;

uniform sampler2D screen_texture : hint_screen_texture, filter_nearest;
uniform vec3 shade = vec3(0.65, 0.64, 0.71);
uniform float desaturate = 0.8;

void fragment() {
	vec3 c = texture(screen_texture, SCREEN_UV).rgb;
	float grey = dot(c, vec3(0.299, 0.587, 0.114));
	COLOR = vec4(mix(c, vec3(grey), desaturate) * shade, 1.0);
}
