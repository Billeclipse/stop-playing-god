// Villager palette swap and outline silhouette (design-v0.3 A4, D92).
// One canvas item draws many villagers, so the per-villager choice cannot be a uniform: the draw call's modulate
// colour carries a CODE instead of a colour, decoded here (VillagerArt.Encode writes it):
//   r = (hair + 8 * body) / 255   body: 0 man, 1 woman, 2 old man, 3 old woman
//   g = clothes / 255
//   b = mode / 255                mode: 0 recolour, 1 selected, 2 hover, 3 law break (silhouettes), 4 plain
//   a = alpha
// Skin (f7c282 / e19a65), the outline (3f2631) and the eyes (262b44) are never changed.
shader_type canvas_item;

uniform vec3 hair[8];
uniform vec3 clothes[8];
uniform vec3 selected_colour = vec3(1.0, 0.88, 0.4);
uniform vec3 hover_colour = vec3(1.0, 0.96, 0.85);
uniform vec3 lawbreak_colour = vec3(1.0, 0.23, 0.19);

const vec3 BROWN_LIGHT = vec3(0.741, 0.424, 0.290);  // bd6c4a
const vec3 BROWN_DARK = vec3(0.463, 0.231, 0.212);   // 763b36
const vec3 GREY_LIGHT = vec3(0.753, 0.796, 0.863);   // c0cbdc
const vec3 GREY_MID = vec3(0.545, 0.608, 0.706);     // 8b9bb4
const vec3 GREY_DARK = vec3(0.322, 0.376, 0.486);    // 52607c
const vec3 DRESS_LIGHT = vec3(0.820, 0.463, 0.816);  // d176d0
const vec3 DRESS_DARK = vec3(0.608, 0.298, 0.639);   // 9b4ca3

varying vec4 code;

void vertex() {
	code = COLOR;
	COLOR = vec4(1.0);
}

bool near(vec3 a, vec3 b) {
	return distance(a, b) < 0.03;
}

float luma(vec3 c) {
	return dot(c, vec3(0.299, 0.587, 0.114));
}

vec3 shaded(vec3 target, vec3 source, vec3 reference) {
	return clamp(target * (luma(source) / luma(reference)), 0.0, 1.0);
}

void fragment() {
	vec4 tex = texture(TEXTURE, UV);
	int r = int(round(code.r * 255.0));
	int body = r / 8;
	int hair_index = r - body * 8;
	int clothes_index = clamp(int(round(code.g * 255.0)), 0, 7);
	int mode = int(round(code.b * 255.0));
	float alpha = tex.a * code.a;
	if (mode == 1) {
		COLOR = vec4(selected_colour, alpha);
	} else if (mode == 2) {
		COLOR = vec4(hover_colour, alpha);
	} else if (mode == 3) {
		COLOR = vec4(lawbreak_colour, alpha);
	} else if (mode == 4) {
		COLOR = vec4(tex.rgb, alpha);
	} else {
		vec2 px = floor(UV / TEXTURE_PIXEL_SIZE);
		float row = mod(px.y, 16.0);
		float col = mod(px.x, 16.0);
		vec3 c = tex.rgb;
		bool brown = near(c, BROWN_LIGHT) || near(c, BROWN_DARK);
		bool grey = near(c, GREY_LIGHT) || near(c, GREY_MID) || near(c, GREY_DARK);
		bool dress = near(c, DRESS_LIGHT) || near(c, DRESS_DARK);
		vec3 h = hair[clamp(hair_index, 0, 7)];
		vec3 k = clothes[clothes_index];
		if (body == 0) {
			// Young man: brown above the shoulders is hair (below it the trousers stay brown); grey is the shirt.
			if (brown && row <= 9.0) { c = shaded(h, c, BROWN_LIGHT); }
			else if (grey) { c = shaded(k, c, GREY_LIGHT); }
		} else if (body == 1) {
			// Young woman: all brown is her long hair; the purple dress is the clothes.
			if (brown) { c = shaded(h, c, BROWN_LIGHT); }
			else if (dress) { c = shaded(k, c, DRESS_LIGHT); }
		} else if (brown && row >= 11.0 && (body == 2 || col < 12.0)) {
			// Elders keep their grey / white hair; the brown robe is the clothes (the old woman's cane, right, stays).
			c = shaded(k, c, BROWN_LIGHT);
		}
		COLOR = vec4(c, alpha);
	}
}
