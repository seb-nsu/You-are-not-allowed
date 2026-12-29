// Regenringe über den gemalten Pfützen (Versuch, nur mit --regenringe). Abwandlung von spatial_regenringe.gdshader aus der
// Spiele-Basis: Der Baustein zeichnet eine deckende Wasserfläche und verbiegt ihre Normale, würde die gemalten
// Leuchtflächen also ersetzen. Hier kommen nur die Ringe selbst additiv dazu, in der Farbe des Neonschilds.
// Idee: „Rain rings on a pond“ aus https://github.com/gokayfem/glsl-studies (MIT, Commit fbd8580), neu geschrieben.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled, fog_disabled;

uniform vec4 farbe : source_color = vec4(1.0, 0.2, 0.5, 1.0);
/// 0 = trocken, 1 = starker Regen.
uniform float regen : hint_range(0.0, 1.0) = 0.6;
/// Größe einer Tropfenzelle in Metern. Ein Ring wird höchstens so groß.
uniform float zelle : hint_range(0.05, 2.0) = 0.55;
/// Tropfen je Sekunde und Zelle.
uniform float takt : hint_range(0.2, 4.0) = 0.9;
uniform float staerke : hint_range(0.0, 1.0) = 0.6;
/// Halbe Breite und vorderes Ende des Teppichs in Metern (<c>ClubStreet.Street</c>), dort keine Ringe.
uniform vec2 teppich = vec2(0.88, 3.42);
/// Rastergröße in Metern, passend zu den groben Bodentexturen.
uniform float raster : hint_range(0.005, 0.1) = 0.02;

varying vec3 welt;

void vertex() { welt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

float hash(ivec2 p, int salt) {
	uint h = uint(p.x) * 374761393u + uint(p.y) * 668265263u + uint(salt) * 2246822519u;
	h = (h ^ (h >> 13u)) * 1274126177u;
	h = h ^ (h >> 16u);
	return float(h & 0xFFFFu) / 65535.0;
}

// Helligkeit aller Ringe an der Stelle p (in Zellen).
float ringe(vec2 p) {
	ivec2 mitte = ivec2(floor(p));
	float hell = 0.0;
	for (int y = -1; y <= 1; y++)
	for (int x = -1; x <= 1; x++) {
		ivec2 c = mitte + ivec2(x, y);
		float zeit = TIME * takt + hash(c, 1) * 7.0;
		int runde = int(floor(zeit));
		if (hash(c, 11 + runde * 3) > regen) continue;
		float alter = fract(zeit);
		vec2 ort = vec2(c) + 0.2 + 0.6 * vec2(hash(c, 12 + runde * 3), hash(c, 13 + runde * 3));
		float abstand = abs(length(p - ort) - alter * 0.6);
		hell += (1.0 - smoothstep(0.02, 0.07, abstand)) * (1.0 - alter) * (1.0 - alter);
	}
	return hell;
}

void fragment() {
	vec2 ort = (floor(welt.xz / raster) + 0.5) * raster;
	// Zum Rand der Pfütze hin auslaufen, wie die gemalte Fläche darunter.
	float rand = 1.0 - smoothstep(0.55, 1.0, length(UV * 2.0 - 1.0));
	// Auf dem Teppich vor der Tür steht kein Wasser.
	if (abs(ort.x) < teppich.x && ort.y < teppich.y) rand = 0.0;
	ALBEDO = farbe.rgb * ringe(ort / zelle) * staerke * rand;
}
