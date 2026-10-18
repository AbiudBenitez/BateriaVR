# -*- coding: utf-8 -*-
"""
Lee una escena de Unity y resume el entorno: jerarquia, transformadas y ajustes de render.

Hace falta para REPLICAR EN CODIGO lo que alguien ajusto a mano en el editor. El diff de un
.unity no sirve: Unity reescribe los identificadores al guardar y cinco mil lineas cambian
aunque solo se haya movido un objeto.

Se parsea a mano y no con un lector de YAML porque el formato de Unity usa etiquetas propias
(`!u!104 &`) que los lectores corrientes rechazan.
"""
import re
import sys
from collections import defaultdict

CLASES = {"1": "GameObject", "4": "Transform", "104": "RenderSettings",
          "108": "Light", "1001": "PrefabInstance"}


def documentos(texto):
    """Parte el archivo en (clase, fileID, cuerpo)."""
    partes = re.split(r"^--- !u!(\d+) &(\d+)", texto, flags=re.M)
    for i in range(1, len(partes), 3):
        yield partes[i], partes[i + 1], partes[i + 2]


def campo(cuerpo, nombre):
    m = re.search(r"^\s*%s:\s*(.+)$" % re.escape(nombre), cuerpo, re.M)
    return m.group(1).strip() if m else None


def vector(cuerpo, nombre):
    m = re.search(r"%s:\s*\{x:\s*([-\d.e]+),\s*y:\s*([-\d.e]+),\s*z:\s*([-\d.e]+)" % nombre, cuerpo)
    return tuple(float(x) for x in m.groups()) if m else None


def color(cuerpo, nombre):
    m = re.search(r"%s:\s*\{r:\s*([-\d.e]+),\s*g:\s*([-\d.e]+),\s*b:\s*([-\d.e]+)" % nombre, cuerpo)
    return tuple(float(x) for x in m.groups()) if m else None


def main(ruta):
    texto = open(ruta, encoding="utf-8").read()

    objetos, transformadas, render, luces = {}, {}, None, []
    # Los modelos colocados por el constructor son PrefabInstance, no Transform: sus
    # posiciones viven como modificaciones sueltas dentro del documento 1001.
    instancias = []

    for clase, fid, cuerpo in documentos(texto):
        if clase == "1":
            objetos[fid] = campo(cuerpo, "m_Name") or "?"
        elif clase == "4":
            go = re.search(r"m_GameObject:\s*\{fileID:\s*(\d+)", cuerpo)
            padre = re.search(r"m_Father:\s*\{fileID:\s*(\d+)", cuerpo)
            transformadas[fid] = {
                "go": go.group(1) if go else None,
                "padre": padre.group(1) if padre else "0",
                "pos": vector(cuerpo, "m_LocalPosition"),
                "esc": vector(cuerpo, "m_LocalScale"),
            }
        elif clase == "1001":
            padre = re.search(r"m_TransformParent:\s*\{fileID:\s*(\d+)", cuerpo)
            nombre = re.search(r"propertyPath:\s*m_Name\s*\n\s*value:\s*(.+)", cuerpo)
            def mod(eje, prop):
                m = re.search(r"propertyPath:\s*%s\.%s\s*\n\s*value:\s*([-\d.e]+)" % (prop, eje), cuerpo)
                return float(m.group(1)) if m else None
            instancias.append({
                "padre": padre.group(1) if padre else "0",
                "nombre": (nombre.group(1).strip() if nombre else "?"),
                "pos": tuple(mod(e, "m_LocalPosition") or 0.0 for e in "xyz"),
                "esc": tuple(mod(e, "m_LocalScale") or 1.0 for e in "xyz"),
            })
        elif clase == "104":
            render = cuerpo
        elif clase == "108":
            luces.append(cuerpo)

    # --- jerarquia bajo Entorno ---
    hijos = defaultdict(list)
    for fid, t in transformadas.items():
        hijos[t["padre"]].append(fid)

    raiz = None
    for fid, t in transformadas.items():
        if t["go"] and objetos.get(t["go"]) == "Entorno":
            raiz = fid
            break

    print("=== %s ===\n" % ruta.split("/")[-1])

    if raiz is None:
        print("  No hay objeto 'Entorno' en la escena.")
    else:
        print("  JERARQUIA DEL ENTORNO\n")
        for h in hijos[raiz]:
            t = transformadas[h]
            nombre = objetos.get(t["go"], "?")
            nietos = hijos.get(h, [])
            inst = [i for i in instancias if i["padre"] == h]
            linea = "    %-18s" % nombre
            if t["pos"]:
                linea += " pos(%6.2f,%6.2f,%6.2f)" % t["pos"]
            if t["esc"] and any(abs(v - 1.0) > 0.001 for v in t["esc"]):
                linea += " esc(%.2f,%.2f,%.2f)" % t["esc"]
            total = len(nietos) + len(inst)
            if total:
                linea += "  [%d objetos]" % total
            print(linea)

            # estadistica de los hijos: es lo que permite replicar una colocacion aleatoria
            if total:
                radios, escalas, alturas, nombres = [], [], [], set()
                for n in nietos:
                    tn = transformadas[n]
                    if tn["pos"]:
                        x, y, z = tn["pos"]
                        radios.append((x * x + z * z) ** 0.5)
                        alturas.append(y)
                    if tn["esc"]:
                        escalas.append(tn["esc"][0])
                for i in inst:
                    x, y, z = i["pos"]
                    radios.append((x * x + z * z) ** 0.5)
                    alturas.append(y)
                    escalas.append(i["esc"][0])
                    nombres.add(re.sub(r"[\s(]*\d*\)?$", "", i["nombre"]))
                if nombres:
                    muestra = sorted(nombres)[:3]
                    print("        modelos %s%s" % (", ".join(muestra),
                                                    " ..." if len(nombres) > 3 else ""))
                if radios:
                    print("        radio   %.1f a %.1f m" % (min(radios), max(radios)))
                if alturas and (max(alturas) - min(alturas)) > 0.01:
                    print("        altura  %.1f a %.1f m" % (min(alturas), max(alturas)))
                if escalas:
                    print("        escala  %.3f a %.3f" % (min(escalas), max(escalas)))

    # --- ajustes de render ---
    if render:
        print("\n  RENDER\n")
        niebla = campo(render, "m_Fog")
        print("    niebla        %s" % ("si" if niebla == "1" else "no"))
        c = color(render, "m_FogColor")
        if c:
            print("    color niebla  (%.3f, %.3f, %.3f)" % c)
        for k, et in (("m_FogDensity", "densidad"), ("m_FogMode", "modo"),
                      ("m_LinearFogStart", "inicio lineal"), ("m_LinearFogEnd", "fin lineal")):
            v = campo(render, k)
            if v:
                print("    %-13s %s" % (et, v))
        for k, et in (("m_AmbientSkyColor", "ambiente cielo"),
                      ("m_AmbientEquatorColor", "ambiente ecuador"),
                      ("m_AmbientGroundColor", "ambiente suelo")):
            c = color(render, k)
            if c:
                print("    %-17s (%.3f, %.3f, %.3f)" % (et, c[0], c[1], c[2]))
        sk = re.search(r"m_SkyboxMaterial:\s*\{fileID:\s*(\d+),\s*guid:\s*([0-9a-f]*)", render)
        if sk:
            print("    skybox        fileID %s guid %s" % (sk.group(1), sk.group(2)[:12] or "(interno)"))

    # --- luces ---
    for i, l in enumerate(luces):
        tipo = campo(l, "m_Type")
        if tipo != "1":          # 1 = direccional
            continue
        print("\n  LUZ DIRECCIONAL\n")
        c = color(l, "m_Color")
        if c:
            print("    color         (%.3f, %.3f, %.3f)" % c)
        for k, et in (("m_Intensity", "intensidad"), ("m_Shadows", "sombras"),
                      ("m_ShadowStrength", "fuerza sombra"), ("m_BounceIntensity", "rebote")):
            v = campo(l, k)
            if v:
                print("    %-13s %s" % (et, v))
        break


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "Assets/Scenes/Cap04_Pad.unity")
