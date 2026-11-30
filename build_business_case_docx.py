# -*- coding: utf-8 -*-
"""Genera BUSINESS_CASE_GUIA_COMPLETA.docx exclusivamente desde el PDF fuente."""

from docx import Document
from docx.shared import Pt, Cm, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_BREAK
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.section import WD_SECTION
from docx.oxml import OxmlElement
from docx.oxml.ns import qn

OUT = r"C:\Tareas NET\Citas Médicas\MedicalAppointments_v2\BUSINESS_CASE_GUIA_COMPLETA.docx"

AZUL = RGBColor(0x1F, 0x3A, 0x5F)
AZUL_CLARO = "DCE6F1"
GRIS = "F2F4F7"
AMARILLO = "FFF2CC"

doc = Document()

# ---------------------------------------------------------------- estilos
normal = doc.styles["Normal"]
normal.font.name = "Calibri"
normal.font.size = Pt(11)
normal.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
normal.paragraph_format.space_after = Pt(6)

for name, size, color in [
    ("Heading 1", 16, AZUL),
    ("Heading 2", 13, AZUL),
    ("Heading 3", 11, AZUL),
]:
    st = doc.styles[name]
    st.font.name = "Calibri"
    st.font.size = Pt(size)
    st.font.bold = True
    st.font.color.rgb = color
    st.paragraph_format.space_before = Pt(12)
    st.paragraph_format.space_after = Pt(6)

sec = doc.sections[0]
sec.top_margin = Cm(2.2)
sec.bottom_margin = Cm(2.2)
sec.left_margin = Cm(2.5)
sec.right_margin = Cm(2.5)


def setup_numbering():
    numbering = doc.part.numbering_part.element
    aids = [int(e.get(qn("w:abstractNumId"))) for e in numbering.findall(qn("w:abstractNum"))]
    nids = [int(e.get(qn("w:numId"))) for e in numbering.findall(qn("w:num"))]
    aid = max(aids) + 1 if aids else 0
    nid = max(nids) + 1 if nids else 1

    abstract = OxmlElement("w:abstractNum")
    abstract.set(qn("w:abstractNumId"), str(aid))
    multi = OxmlElement("w:multiLevelType")
    multi.set(qn("w:val"), "singleLevel")
    abstract.append(multi)
    lvl = OxmlElement("w:lvl")
    lvl.set(qn("w:ilvl"), "0")
    for tag, val in [("w:start", "1"), ("w:numFmt", "decimal"),
                     ("w:lvlText", "%1."), ("w:lvlJc", "left")]:
        el = OxmlElement(tag)
        el.set(qn("w:val"), val)
        lvl.append(el)
    ppr = OxmlElement("w:pPr")
    ind = OxmlElement("w:ind")
    ind.set(qn("w:left"), "0")
    ind.set(qn("w:hanging"), "400")
    ppr.append(ind)
    lvl.append(ppr)
    abstract.append(lvl)

    first_num = numbering.find(qn("w:num"))
    if first_num is not None:
        first_num.addprevious(abstract)
    else:
        numbering.append(abstract)

    num = OxmlElement("w:num")
    num.set(qn("w:numId"), str(nid))
    ref = OxmlElement("w:abstractNumId")
    ref.set(qn("w:val"), str(aid))
    num.append(ref)
    numbering.append(num)
    return nid


NUM_ID = setup_numbering()


def h1(text):
    p = doc.add_paragraph(style="Heading 1")
    p.add_run(text)
    if text != "Índice":
        ppr = p._p.get_or_add_pPr()
        numpr = OxmlElement("w:numPr")
        ilvl = OxmlElement("w:ilvl")
        ilvl.set(qn("w:val"), "0")
        numid = OxmlElement("w:numId")
        numid.set(qn("w:val"), str(NUM_ID))
        numpr.append(ilvl)
        numpr.append(numid)
        ppr.append(numpr)
    return p


def h2(text):
    return doc.add_paragraph(text, style="Heading 2")


def h3(text):
    return doc.add_paragraph(text, style="Heading 3")


def para(text, bold=False, italic=False, align=None, size=None):
    p = doc.add_paragraph()
    r = p.add_run(text)
    r.bold = bold
    r.italic = italic
    if size:
        r.font.size = Pt(size)
    if align is not None:
        p.alignment = align
    return p


def bullet(text, level=0):
    p = doc.add_paragraph(text, style="List Bullet" if level == 0 else "List Bullet 2")
    p.paragraph_format.space_after = Pt(3)
    return p


def numbered(text):
    p = doc.add_paragraph(text, style="List Number")
    p.paragraph_format.space_after = Pt(3)
    return p


def shade(cell, color):
    tcPr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:val"), "clear")
    shd.set(qn("w:fill"), color)
    tcPr.append(shd)


def table(headers, rows, widths=None, header_color=AZUL_CLARO, font_size=9):
    t = doc.add_table(rows=1, cols=len(headers))
    t.style = "Table Grid"
    t.alignment = WD_TABLE_ALIGNMENT.CENTER
    t.autofit = True
    hdr = t.rows[0].cells
    for i, text in enumerate(headers):
        hdr[i].text = ""
        p = hdr[i].paragraphs[0]
        r = p.add_run(str(text))
        r.bold = True
        r.font.size = Pt(font_size)
        shade(hdr[i], header_color)
    for ridx, row in enumerate(rows):
        cells = t.add_row().cells
        for i, value in enumerate(row):
            cells[i].text = ""
            p = cells[i].paragraphs[0]
            r = p.add_run(str(value))
            r.font.size = Pt(font_size)
            p.paragraph_format.space_after = Pt(2)
            if ridx % 2 == 1:
                shade(cells[i], GRIS)
    if widths:
        for row in t.rows:
            for i, w in enumerate(widths):
                row.cells[i].width = Cm(w)
    doc.add_paragraph().paragraph_format.space_after = Pt(2)
    return t


def add_field(paragraph, instruction, placeholder=""):
    run = paragraph.add_run()
    b = OxmlElement("w:fldChar")
    b.set(qn("w:fldCharType"), "begin")
    i = OxmlElement("w:instrText")
    i.set(qn("xml:space"), "preserve")
    i.text = instruction
    s = OxmlElement("w:fldChar")
    s.set(qn("w:fldCharType"), "separate")
    txt = OxmlElement("w:t")
    txt.text = placeholder
    e = OxmlElement("w:fldChar")
    e.set(qn("w:fldCharType"), "end")
    for el in (b, i, s, txt, e):
        run._r.append(el)


# ---------------------------------------------------------------- encabezado / pie
header = sec.header.paragraphs[0]
header.text = "Guía de Estudio y Evaluación · Business Case"
header.alignment = WD_ALIGN_PARAGRAPH.RIGHT
for r in header.runs:
    r.font.size = Pt(8)
    r.font.color.rgb = RGBColor(0x70, 0x70, 0x70)

footer = sec.footer.paragraphs[0]
footer.alignment = WD_ALIGN_PARAGRAPH.CENTER
footer.add_run("Página ").font.size = Pt(8)
add_field(footer, " PAGE ", "1")
footer.add_run(" de ").font.size = Pt(8)
add_field(footer, " NUMPAGES ", "1")
for r in footer.runs:
    r.font.size = Pt(8)

# ---------------------------------------------------------------- portada
para("", align=WD_ALIGN_PARAGRAPH.CENTER)
p = para("BUSINESS CASE", bold=True, align=WD_ALIGN_PARAGRAPH.CENTER, size=28)
p.paragraph_format.space_before = Pt(40)
p = para("¿Vale la pena invertir?", bold=True, align=WD_ALIGN_PARAGRAPH.CENTER, size=20)
p.paragraph_format.space_after = Pt(10)
para("Guía completa de estudio, evaluación y formulación", align=WD_ALIGN_PARAGRAPH.CENTER, size=14)
para("Conceptos, criterios de decisión, rúbrica, checklist y banco de preguntas",
     align=WD_ALIGN_PARAGRAPH.CENTER, size=12)
para("", align=WD_ALIGN_PARAGRAPH.CENTER)
para("Material académico basado exclusivamente en el contenido teórico evaluable del documento fuente.",
     align=WD_ALIGN_PARAGRAPH.CENTER, italic=True, size=10)

doc.add_paragraph().add_run().add_break(WD_BREAK.PAGE)
table(
    ["Dato", "Información"],
    [
        ["Institución", "UPES"],
        ["Fecha del documento fuente", "16-Nov-2026"],
        ["Autor del documento fuente", "Mtro. Salvador Vladimir Martinez"],
        ["Título del documento fuente", "Business Case. ¿Vale la pena invertir? Conceptos, criterios de decisión y tres ejemplos prácticos"],
        ["Extension del fuente", "23 páginas"],
        ["Páginas utilizadas", "1–7 y 13 (marco teórico)"],
        ["Páginas excluidas", "8–12 (ejemplos prácticos) y 14–23 (caso ficticio)"],
        ["Destino", "Estudio y preparación de evaluación académica"],
    ],
    widths=[5.0, 11.5],
)
para("La exclusión de las páginas 8–12 y 14–23 es una decisión metodológica deliberada: el encargo exige trabajar únicamente sobre conceptos, criterios, estructuras y elementos evaluables, sin resolver ni resumir ejemplos, casos ilustrativos ni escenarios ficticios.",
     italic=True, size=9)

doc.add_paragraph().add_run().add_break(WD_BREAK.PAGE)

# ---------------------------------------------------------------- índice
h1("Índice")
p = doc.add_paragraph()
add_field(p, ' TOC \\o "1-2" \\h \\z \\u ', "Actualice este campo en Word para mostrar el índice.")
para("Nota: el índice es un campo dinámico de Word. Si no se muestra, seleccione el campo y pulse F9.",
     italic=True, size=9)
doc.add_paragraph().add_run().add_break(WD_BREAK.PAGE)

# ---------------------------------------------------------------- 3
h1("Introducción")
para("El presente documento constituye una guía académica de estudio y evaluación construida a partir del material teórico de un caso de negocio. Su propósito es fijar los conceptos, definiciones, estructuras obligatorias, criterios de decisión, indicadores, beneficios, limitaciones, riesgos y responsabilidades que un docente puede legítimamente evaluar.")
para("Se respeta estrictamente el criterio de excluir todo ejemplo práctico, caso desarrollado, ejercicio demostrativo, escenario ficticio y resolución paso a paso. En consecuencia, no se reproducen cifras, nombres de organizaciones, plazos ni metas provenientes de las secciones ilustrativas del material original.")
para("La guía se organiza en dos bloques. El primero presenta el marco conceptual y los componentes del caso de negocio. El segundo constituye una herramienta de evaluación: rúbrica sobre diez puntos, checklist de verificación, guía de estudio y banco de preguntas con respuestas. Se incorpora además una matriz de trazabilidad que vincula cada afirmación con la página del documento fuente del que proviene.")

# ---------------------------------------------------------------- 4
h1("Conceptos Fundamentales")
para("A continuación se enumeran los conceptos que constituyen el núcleo evaluable del tema.")

h2("2.1 Naturaleza del caso de negocio")
bullet("Un caso de negocio justifica una inversión al comparar alternativas, beneficios, costos y riesgos.")
bullet("El caso de negocio sustenta la decisión; el plan de proyecto detalla su ejecución. Son documentos complementarios y no intercambiables.")
bullet("La función del caso de negocio no es resolver la ejecución, sino sustentar la decisión y hacer explícitas las alternativas.")

h2("2.2 Las cuatro funciones del caso de negocio")
table(
    ["Función", "Contenido según el documento", "Pregunta que responde"],
    [
        ["01 Plantea", "Define el problema y el costo de seguir igual.", "¿Por qué actuar?"],
        ["02 Compara", "Evalúa opciones, incluida la situación actual.", "¿Qué opción conviene?"],
        ["03 Recomienda", "Solicita una decisión y los recursos necesarios.", "¿Qué se solicita?"],
        ["04 Da seguimiento", "Contrasta resultados con lo prometido.", "¿Qué ocurrió después?"],
    ],
    widths=[3.5, 8.0, 5.0],
)

h2("2.3 Costo de no actuar y situación actual")
bullet("El costo de seguir igual es parte inseparable del planteamiento del problema.")
bullet("La situación actual debe incluirse como una opción más dentro de la comparación.")
bullet("La comparación transparente exige criterios comunes entre alternativas, incluida la opción de no invertir.")

h2("2.4 Supuestos, evidencia y verificabilidad")
bullet("Los supuestos verificables distinguen datos, estimaciones y promesas.")
bullet("La evidencia es aportada por los especialistas; el patrocinador responde por el valor.")
bullet("Un pronóstico optimista infla el valor, por lo que se requiere probar un escenario conservador.")

h2("2.5 Factores y criterios de decisión")
bullet("La decisión puede ser aprobar, ajustar, posponer o rechazar.")
bullet("La comparación exige alternativas comparables, costo total y beneficio verificable.")
bullet("La decisión debe considerar supuestos críticos, escenario conservador y mitigaciones.")
bullet("También debe identificarse quién responde por el resultado: patrocinador, presupuesto, hitos e indicadores de éxito.")
bullet("Una recomendación queda lista para decidir cuando cuenta con una recomendación sustentada y una solicitud concreta de recursos.")

h2("2.6 Indicadores del método de evaluación")
bullet("Flujo neto anual: beneficios monetarios anuales menos costos recurrentes anuales.")
bullet("Recuperación simple o payback: inversión inicial entre flujo neto anual, expresado en años.")
bullet("ROI simple a tres años: tres veces el flujo neto anual menos la inversión inicial, dividido entre la inversión inicial, por cien.")
bullet("Para decisiones reales se requiere además considerar el valor actual neto con flujos descontados y los riesgos y beneficios que no se monetizan.")

# ---------------------------------------------------------------- 5
h1("Definiciones Clave")
table(
    ["Término", "Definición extraída del documento"],
    [
        ["Caso de negocio", "Justifica una inversión al comparar alternativas, beneficios, costos y riesgos."],
        ["Costo de seguir igual", "El costo de no actuar; se define junto con el problema."],
        ["Alternativas", "Opciones evaluadas, incluida la situación actual."],
        ["Opción preferida", "La opción seleccionada dentro del análisis económico."],
        ["Resumen ejecutivo", "Presenta la recomendación y la aprobación solicitada."],
        ["Patrocinador", "Dueño del caso de negocio; justifica la necesidad y responde por el valor."],
        ["Especialistas", "Aportan evidencia al caso de negocio."],
        ["Supuestos verificables", "Distinguen datos, estimaciones y promesas."],
        ["Flujo neto anual", "Beneficios monetarios anuales menos costos recurrentes anuales."],
        ["Recuperación simple (payback)", "Inversión inicial ÷ flujo neto anual; se expresa en años."],
        ["ROI simple a 3 años", "[(3 × flujo neto anual − inversión inicial) ÷ inversión inicial] × 100."],
        ["VAN (valor actual neto)", "Aspecto pendiente en decisiones reales, con flujos descontados."],
        ["Escenario conservador", "Prueba utilizada para reducir el riesgo de un pronóstico optimista."],
        ["Seguimiento", "Contraste de resultados con lo prometido."],
    ],
    widths=[4.8, 11.7],
)

# ---------------------------------------------------------------- 6
h1("Elementos del Business Case")
para("El documento establece cinco elementos esenciales y un resumen ejecutivo que los sintetiza. Su omisión constituye una falta estructural.")

h2("4.1 Los cinco elementos esenciales")
table(
    ["Orden", "Elemento", "Contenido obligatorio"],
    [
        ["01", "Estratégico", "Problema, objetivos, alcance y costo de no actuar."],
        ["02", "Económico", "Alternativas, beneficios, costos, riesgos y opción preferida."],
        ["03", "Comercial", "Proveedores, compras, contratos y condiciones de entrega."],
        ["04", "Financiero", "Inversión, costos recurrentes, presupuesto y flujo de caja."],
        ["05", "Gestión", "Responsables, cronograma, indicadores y revisión de beneficios."],
    ],
    widths=[2.0, 3.5, 11.0],
)

h2("4.2 Resumen ejecutivo")
para("El resumen ejecutivo presenta la recomendación y la aprobación solicitada. Debe expresar una recomendación sustentada y una solicitud concreta de recursos.")

h2("4.3 Preguntas estructurales de un caso listo para decidir")
table(
    ["Pregunta", "Contenido exigido"],
    [
        ["¿Por qué actuar?", "Problema medido, objetivo y costo de seguir igual."],
        ["¿Qué opción conviene?", "Alternativas comparables, costo total y beneficio verificable."],
        ["¿Qué puede fallar?", "Supuestos críticos, escenario conservador y mitigaciones."],
        ["¿Quién responde por el resultado?", "Patrocinador, presupuesto, hitos e indicadores de éxito."],
    ],
    widths=[5.0, 11.5],
)

h2("4.4 Resultado del proceso decisorio")
para("La decisión puede ser aprobar, ajustar, posponer o rechazar. Cualquier otra salida no corresponde al esquema del documento.")

# ---------------------------------------------------------------- 7
h1("Beneficios")
para("El documento distingue beneficios para la organización y ventajas del método. Ambos deben distinguirse en una respuesta académica.")

table(
    ["Beneficio para la organización", "Ventaja del método"],
    [
        ["Mejor uso del presupuesto: prioriza iniciativas con valor justificable.", "Comparación transparente: usa criterios comunes entre alternativas."],
        ["Menor exposición a sorpresas: hace visibles costos, dependencias y riesgos.", "Supuestos verificables: distingue datos, estimaciones y promesas."],
        ["Responsabilidad por resultados: asigna dueños e indicadores a los beneficios.", "Decisiones revisables: permite ajustar o detener una inversión."],
    ],
    widths=[8.2, 8.3],
)
para("Condición señalada por el documento: estos beneficios dependen de la calidad del análisis y del seguimiento posterior. Por tanto, no deben presentarse como resultados automáticos de elaborar el documento.")

# ---------------------------------------------------------------- 8
h1("Limitaciones y Riesgos Potenciales")
h2("6.1 Riesgos potenciales derivados del método")
para("Los riesgos potenciales se derivan de las limitaciones declaradas: demora o costo del análisis, influencia de supuestos optimistas, sesgo hacia una solución favorita, obsolescencia del contenido y desconexión entre aprobación y resultado. Su identificación permite formular mitigaciones y prevé la revisión posterior de beneficios.")
table(
    ["Limitación", "Qué puede pasar", "Cómo reducirla"],
    [
        ["Requiere tiempo y datos", "El análisis cuesta o demora decisiones.", "Ajustar el detalle al tamaño y riesgo."],
        ["Depende de supuestos", "Un pronóstico optimista infla el valor.", "Probar un escenario conservador."],
        ["Puede sesgar la decisión", "Se usa para defender una solución favorita.", "Comparar opciones reales y seguir igual."],
        ["Puede quedar obsoleto", "Cambian precios, demanda o prioridades.", "Revisar en hitos y después de implementar."],
    ],
    widths=[4.0, 6.2, 6.3],
)
bullet("La aprobación no garantiza el resultado del proyecto.")
bullet("Los beneficios dependen de la calidad del análisis y del seguimiento posterior.")
bullet("Para decisiones reales faltan el valor actual neto con flujos descontados y la consideración de riesgos y beneficios no monetizados.")
bullet("El método se presenta con supuestos de simplificación: unidades monetarias en USD, flujos constantes y ausencia de impuestos, financiación, descuento y valor residual.")

# ---------------------------------------------------------------- 9
h1("Roles y Responsabilidades")
table(
    ["Destinatario", "Pregunta principal", "Papel en la decisión"],
    [
        ["Gerencia o comité", "¿Conviene y encaja con la estrategia?", "Aprueba, condiciona o rechaza."],
        ["Finanzas", "¿Podemos pagarlo y crea valor?", "Valida cifras, caja y supuestos."],
        ["Área solicitante y patrocinador", "¿Qué problema resuelve?", "Justifica la necesidad y responde por el valor."],
        ["Operaciones, TI y compras", "¿Podemos implementarlo?", "Revisan capacidad, proveedores y riesgos."],
    ],
    widths=[4.3, 5.7, 6.5],
)
para("El patrocinador es dueño del caso de negocio; los especialistas aportan evidencia. La gestión del caso incluye responsables, cronograma, indicadores y revisión de beneficios, además de presupuesto, hitos e indicadores de éxito.")
para("Responsabilidad por resultados: asignar dueños e indicadores a los beneficios es una de las ventajas declaradas del método.")

# ---------------------------------------------------------------- 10
h1("Aspectos Estratégicos")
bullet("El elemento estratégico contiene problema, objetivos, alcance y costo de no actuar.")
bullet("La gerencia o comité evalúa si la iniciativa conviene y encaja con la estrategia.")
bullet("El área solicitante y el patrocinador justifican la necesidad y responden por el valor.")
bullet("El planteamiento exige un problema medido, un objetivo y el costo de seguir igual.")
bullet("La decisión de invertir debe ser revisable: permite ajustar o detener una inversión.")

# ---------------------------------------------------------------- 11
h1("Aspectos Económicos")
bullet("El elemento económico comprende alternativas, beneficios, costos, riesgos y opción preferida.")
bullet("La comparación debe incluir la situación actual y emplear criterios comunes entre alternativas.")
bullet("Se requiere un costo total comparable y un beneficio verificable.")
bullet("Los supuestos críticos, el escenario conservador y las mitigaciones responden a la pregunta ¿qué puede fallar?")
bullet("Deben hacerse visibles costos, dependencias y riesgos para reducir la exposición a sorpresas.")
bullet("La opción de defender una solución favorita se corrige comparando opciones reales y la opción de seguir igual.")

# ---------------------------------------------------------------- 12
h1("Aspectos Comerciales")
bullet("El elemento comercial comprende proveedores, compras, contratos y condiciones de entrega.")
bullet("Operaciones, TI y compras revisan capacidad, proveedores y riesgos.")
bullet("La pregunta que orienta a estos actores es ¿podemos implementarlo?")
bullet("Las condiciones de entrega forman parte de la estructura obligatoria y no un detalle opcional.")

# ---------------------------------------------------------------- 13
h1("Aspectos Financieros")
para("El elemento financiero comprende inversión, costos recurrentes, presupuesto y flujo de caja. Finanzas valida cifras, caja y supuestos.")
table(
    ["Indicador", "Expresión literal del documento", "Unidad / alcance"],
    [
        ["Flujo neto anual", "Beneficios monetarios anuales menos costos recurrentes anuales.", "Importe anual."],
        ["Recuperación simple (payback)", "Inversión inicial ÷ flujo neto anual.", "Años."],
        ["ROI simple a 3 años", "[(3 × flujo neto anual − inversión inicial) ÷ inversión inicial] × 100.", "Porcentaje."],
        ["VAN", "Valor actual neto con flujos descontados.", "Aspecto pendiente para decisiones reales."],
    ],
    widths=[4.2, 8.0, 4.3],
)
para("Supuestos declarados en el método presentado: USD, flujos constantes, sin impuestos, financiación, descuento ni valor residual. El documento advierte además que faltan por considerar los riesgos y beneficios que no se monetizan.")

# ---------------------------------------------------------------- 14
h1("Aspectos de Gestión")
bullet("El elemento de gestión comprende responsables, cronograma, indicadores y revisión de beneficios.")
bullet("El seguimiento contrasta resultados con lo prometido.")
bullet("La revisión debe realizarse en hitos y después de implementar, para mitigar la obsolescencia del caso.")
bullet("El caso listo para decidir exige patrocinador, presupuesto, hitos e indicadores de éxito.")
bullet("Asignar dueños e indicadores a los beneficios concreta la responsabilidad por resultados.")
bullet("La aprobación no garantiza el resultado del proyecto: el seguimiento es una función autónoma del caso de negocio.")

# ---------------------------------------------------------------- 15
h1("Rúbrica de Evaluación")
para("Valor total: 10 puntos. La evidencia esperada se formula exclusivamente con contenidos de las páginas teóricas del documento fuente.")
table(
    ["Criterio", "Puntos", "Evidencia Esperada", "Error Frecuente"],
    [
        ["C1. Planteamiento del problema y costo de no actuar", "1.5", "Problema medido, objetivo, alcance y costo de seguir igual.", "Describir el problema sin medirlo u omitir el costo de no actuar."],
        ["C2. Alternativas y opción preferida", "1.5", "Opciones comparables, inclusión de la situación actual, costo total, beneficio verificable y opción preferida.", "Comparar solo la opción favorecida o excluir la situación actual."],
        ["C3. Estructura de los cinco elementos y resumen ejecutivo", "1.5", "Estratégico, Económico, Comercial, Financiero y Gestión, más resumen ejecutivo con recomendación y aprobación solicitada.", "Omitir el elemento comercial o de gestión, o confundir el resumen con el plan de proyecto."],
        ["C4. Coherencia estratégica y destinatarios", "1.0", "Encaje con la estrategia, preguntas de gerencia, finanzas, área solicitante y operaciones/TI/compras.", "Redactar para un solo destinatario o no vincular la decisión con la estrategia."],
        ["C5. Beneficios, costos y riesgos", "1.0", "Beneficios para la organización, ventajas del método, costos, dependencias y riesgos visibles.", "Presentar solo beneficios o tratar las ventajas del método como beneficios organizacionales."],
        ["C6. Cálculo del flujo neto, payback y ROI simple a 3 años", "1.5", "Aplicación correcta de las tres expresiones y expresión del payback en años.", "Confundir beneficio bruto con flujo neto u olvidar convertir el payback a años."],
        ["C7. Supuestos, escenario conservador y mitigaciones", "1.0", "Supuestos verificables, distinción entre datos, estimaciones y promesas, escenario conservador y mitigaciones.", "Usar un pronóstico optimista sin contraste o no identificar supuestos críticos."],
        ["C8. Responsables, hitos, indicadores y seguimiento", "1.0", "Patrocinador dueño, especialistas que aportan evidencia, presupuesto, hitos, indicadores de éxito y revisión de beneficios.", "Asignar la responsabilidad a un área genérica u omitir la revisión posterior."],
    ],
    widths=[4.2, 1.2, 6.0, 5.1],
)
para("Impacto en la nota: C1, C2, C3 y C6 tienen peso 1.5 por ser el núcleo estructural y cuantitativo; su omisión produce la mayor pérdida parcial. C4, C5, C7 y C8 tienen peso 1.0 y su ausencia debilita la coherencia, la mitigación de riesgos y la gobernanza. Un error en C6 que altere el payback o el ROI se considera fallo sustantivo, no meramente formal.", size=10)

# ---------------------------------------------------------------- 16
h1("Checklist de Verificación")
para("Lista de verificación para revisar un caso de negocio antes de su entrega académica.")
items = [
    "Problema identificado",
    "Objetivos definidos",
    "Alcance definido",
    "Costo de no actuar",
    "Alternativas evaluadas",
    "Beneficios identificados",
    "Costos identificados",
    "Riesgos identificados",
    "Análisis económico realizado",
    "Análisis financiero realizado",
    "Recomendación justificada",
    "Recursos requeridos",
    "Responsable definido",
    "Indicadores definidos",
    "Seguimiento establecido",
    "Situación actual incluida como alternativa",
    "Resumen ejecutivo con recomendación y aprobación solicitada",
    "Cinco elementos esenciales presentes (Estratégico, Económico, Comercial, Financiero y Gestión)",
    "Criterios comunes de comparación entre alternativas",
    "Costo total y beneficio verificable",
    "Supuestos críticos declarados",
    "Escenario conservador probado",
    "Mitigaciones formuladas",
    "Dependencias y proveedores revisados",
    "Contratos y condiciones de entrega considerados",
    "Flujo neto anual, payback y ROI simple a 3 años calculados",
    "VAN y beneficios no monetizados señalados como pendientes en decisiones reales",
    "Patrocinador, presupuesto, hitos e indicadores de éxito identificados",
    "Revisión en hitos y después de implementar prevista",
    "Decisión enunciada como aprobar, ajustar, posponer o rechazar",
]
for it in items:
    p = doc.add_paragraph()
    r = p.add_run("□  ")
    r.bold = True
    p.add_run(it)
    p.paragraph_format.space_after = Pt(2)

# ---------------------------------------------------------------- 17
h1("Guía de Estudio")

h2("15.1 Resumen Ejecutivo")
para("El caso de negocio justifica una inversión comparando alternativas, beneficios, costos y riesgos. Cumple cuatro funciones: plantear el problema y el costo de seguir igual, comparar opciones incluida la situación actual, recomendar una decisión con recursos y dar seguimiento a los resultados prometidos. Se estructura en cinco elementos esenciales —estratégico, económico, comercial, financiero y de gestión— más un resumen ejecutivo. Su evaluación cuantitativa se apoya en el flujo neto anual, la recuperación simple y el ROI simple a tres años, con la advertencia de que las decisiones reales requieren valor actual neto y consideración de beneficios no monetizados. El patrocinador es dueño del caso y los especialistas aportan evidencia. La decisión final puede ser aprobar, ajustar, posponer o rechazar.")

h2("15.2 Conceptos clave")
for c in [
    "Justificación de la inversión mediante comparación.",
    "Costo de seguir igual como parte del planteamiento.",
    "Situación actual como alternativa de comparación.",
    "Diferencia entre sustentar la decisión y detallar la ejecución.",
    "Cinco elementos esenciales y resumen ejecutivo.",
    "Supuestos verificables: datos, estimaciones y promesas.",
    "Flujo neto anual, payback y ROI simple a 3 años.",
    "Escenario conservador y mitigaciones.",
    "Responsabilidad por resultados y seguimiento.",
    "Opciones decisorias: aprobar, ajustar, posponer, rechazar.",
]:
    bullet(c)

h2("15.3 Aspectos que pueden aparecer en examen")
bullet("Identificación de las cuatro funciones y su orden lógico.")
bullet("Clasificación de un enunciado dentro de uno de los cinco elementos esenciales.")
bullet("Asociación de cada destinatario con su pregunta y su papel decisorio.")
bullet("Cálculo de flujo neto anual, payback en años y ROI simple a tres años.")
bullet("Diferenciación entre beneficios para la organización y ventajas del método.")
bullet("Identificación de limitaciones y de la acción correctiva correspondiente.")
bullet("Interpretación de la frase 'la aprobación no garantiza el resultado del proyecto'.")
bullet("Enumeración de la estructura de un caso listo para decidir mediante las cuatro preguntas.")
bullet("Reconocimiento de los supuestos de simplificación del método presentado.")

h2("15.4 Preguntas teóricas posibles")
for q in [
    "¿Qué se compara en un caso de negocio para justificar una inversión?",
    "¿Cuál es la diferencia entre el caso de negocio y el plan de proyecto?",
    "¿Qué significa el costo de seguir igual?",
    "¿Cuáles son los cinco elementos esenciales y qué contiene cada uno?",
    "¿Quién es dueño del caso de negocio y quiénes aportan evidencia?",
    "¿Cómo se calcula el flujo neto anual, el payback y el ROI simple a tres años?",
    "¿Qué falta considerar para decisiones reales según el documento?",
    "¿Qué cuatro opciones de decisión existen?",
    "¿Cómo se reduce el riesgo de un pronóstico optimista?",
    "¿Por qué la aprobación no garantiza el resultado del proyecto?",
]:
    numbered(q)

h2("15.5 Preguntas de análisis")
for q in [
    "¿Por qué incluir la situación actual como una opción más dentro de la comparación?",
    "¿Qué relación existe entre responsabilidad por resultados y seguimiento de beneficios?",
    "¿Cómo se articulan supuestos críticos, escenario conservador y mitigaciones?",
    "¿Por qué un indicador de retorno elevado no basta para decidir?",
    "¿Qué consecuencias tiene sesgar el caso para defender una solución favorita?",
    "¿Cómo se vinculan los destinatarios del caso con los cinco elementos esenciales?",
]:
    numbered(q)

h2("15.6 Errores frecuentes")
for e in [
    "Confundir el caso de negocio con el plan de proyecto.",
    "Omitir el costo de no actuar o no medir el problema.",
    "No incluir la situación actual entre las alternativas.",
    "Dejar fuera el elemento comercial o el de gestión.",
    "Tratar las ventajas del método como beneficios para la organización.",
    "Calcular el payback sin expresarlo en años.",
    "Usar beneficio bruto en lugar de flujo neto anual.",
    "Presentar un pronóstico optimista sin escenario conservador.",
    "No asignar dueños e indicadores a los beneficios.",
    "Suponer que la aprobación garantiza el resultado del proyecto.",
]:
    bullet(e)

h2("15.7 Recomendaciones para obtener la máxima nota")
for r in [
    "Responder con la terminología literal del documento: plantear, comparar, recomendar y dar seguimiento.",
    "Estructurar cualquier respuesta con los cinco elementos esenciales y el resumen ejecutivo.",
    "Escribir las tres fórmulas y señalar sus unidades y supuestos.",
    "Diferenciar con precisión beneficios organizacionales y ventajas del método.",
    "Asociar cada limitación con su acción correctiva correspondiente.",
    "Cerrar toda recomendación con una solicitud concreta de recursos y una opción de decisión explícita.",
    "No introducir ejemplos numéricos ajenos al marco teórico en una respuesta de examen.",
]:
    bullet(r)

# ---------------------------------------------------------------- 18
h1("Banco de Preguntas")

h2("16.1 Opción múltiple")
mc = [
    ("Según el documento, un caso de negocio justifica una inversión al comparar:",
     ["a) Solo costos y beneficios.", "b) Alternativas, beneficios, costos y riesgos.", "c) Únicamente el retorno financiero.", "d) Proveedores y contratos."],
     "b", "Es la definición literal de la página 2."),
    ("La diferencia correcta entre caso de negocio y plan de proyecto es que:",
     ["a) Ambos documentos detallan la ejecución.", "b) El plan sustenta la decisión y el caso detalla la ejecución.", "c) El caso sustenta la decisión y el plan detalla la ejecución.", "d) No existe diferencia."],
     "c", "Afirmación textual de la página 2."),
    ("La función que contrasta resultados con lo prometido es:",
     ["a) Plantea.", "b) Compara.", "c) Recomienda.", "d) Da seguimiento."],
     "d", "Función 04 de la página 2."),
    ("¿Quién es dueño del caso de negocio?",
     ["a) Gerencia.", "b) Finanzas.", "c) Patrocinador.", "d) Compras."],
     "c", "Página 3."),
    ("La pregunta principal asociada a Finanzas es:",
     ["a) ¿Conviene y encaja con la estrategia?", "b) ¿Podemos pagarlo y crea valor?", "c) ¿Qué problema resuelve?", "d) ¿Podemos implementarlo?"],
     "b", "Tabla de destinatarios, página 3."),
    ("El elemento esencial que contiene inversión, costos recurrentes, presupuesto y flujo de caja es:",
     ["a) Estratégico.", "b) Económico.", "c) Comercial.", "d) Financiero."],
     "d", "Elemento 04, página 4."),
    ("El flujo neto anual se define como:",
     ["a) Beneficios monetarios anuales más costos recurrentes.", "b) Beneficios monetarios anuales menos costos recurrentes anuales.", "c) Inversión inicial entre beneficios.", "d) ROI dividido entre tres."],
     "b", "Página 7."),
    ("La recuperación simple (payback) se expresa en:",
     ["a) Meses.", "b) Años.", "c) Porcentaje.", "d) Unidades monetarias."],
     "b", "Página 7: 'El resultado se expresa en años.'"),
    ("¿Cuál de las siguientes NO es una opción de decisión según el documento?",
     ["a) Aprobar.", "b) Ajustar.", "c) Posponer.", "d) Ignorar."],
     "d", "Página 13: aprobar, ajustar, posponer o rechazar."),
    ("Para decisiones reales, el documento señala que falta considerar:",
     ["a) El VAN con flujos descontados y beneficios no monetizados.", "b) Solo el ROI simple.", "c) Únicamente el payback.", "d) La aprobación de gerencia."],
     "a", "Página 7, apartado 'Qué falta considerar'."),
]
for idx, (q, opts, ans, why) in enumerate(mc, 1):
    para(f"{idx}. {q}", bold=True)
    for o in opts:
        para("    " + o, size=10)
    para(f"Respuesta correcta: {ans}. {why}", italic=True, size=9)

h2("16.2 Verdadero o falso")
vf = [
    ("El caso de negocio detalla la ejecución del proyecto.", "Falso", "Quien detalla la ejecución es el plan de proyecto."),
    ("La situación actual debe incluirse como una opción en la comparación.", "Verdadero", "Función 'compara', página 2."),
    ("El patrocinador es dueño del caso de negocio.", "Verdadero", "Página 3."),
    ("El resumen ejecutivo presenta la recomendación y la aprobación solicitada.", "Verdadero", "Página 4."),
    ("El elemento comercial incluye responsables, cronograma e indicadores.", "Falso", "Esos contenidos pertenecen al elemento de gestión."),
    ("Los beneficios del caso dependen de la calidad del análisis y del seguimiento posterior.", "Verdadero", "Página 5."),
    ("Un pronóstico optimista reduce el valor estimado.", "Falso", "Lo infla, según la página 6."),
    ("La aprobación garantiza el resultado del proyecto.", "Falso", "Afirmación contraria en la página 6."),
    ("El payback se expresa en años.", "Verdadero", "Página 7."),
    ("La comparación de opciones reales y de seguir igual reduce el sesgo decisorio.", "Verdadero", "Página 6."),
]
for idx, (s, ans, why) in enumerate(vf, 1):
    para(f"{idx}. {s}", bold=True)
    para(f"Respuesta: {ans}. {why}", italic=True, size=9)

h2("16.3 Desarrollo corto")
dc = [
    ("Enumere las cuatro funciones del caso de negocio.", "Plantea, compara, recomienda y da seguimiento."),
    ("Escriba los cinco elementos esenciales.", "Estratégico, Económico, Comercial, Financiero y Gestión."),
    ("¿Qué contiene el elemento estratégico?", "Problema, objetivos, alcance y costo de no actuar."),
    ("¿Qué contiene el elemento económico?", "Alternativas, beneficios, costos, riesgos y opción preferida."),
    ("Defina flujo neto anual.", "Beneficios monetarios anuales menos costos recurrentes anuales."),
    ("Escriba la fórmula del payback simple.", "Inversión inicial ÷ flujo neto anual, expresado en años."),
    ("¿Qué distingue a un supuesto verificable?", "Distingue datos, estimaciones y promesas."),
    ("¿Cómo se reduce el riesgo de obsolescencia del caso?", "Revisando en hitos y después de implementar."),
    ("¿Qué debe contener un caso listo para decidir?", "Recomendación sustentada y solicitud concreta de recursos."),
    ("Enumere las cuatro opciones de decisión.", "Aprobar, ajustar, posponer o rechazar."),
]
for idx, (q, ans) in enumerate(dc, 1):
    para(f"{idx}. {q}", bold=True)
    para(f"Respuesta esperada: {ans}", italic=True, size=9)

h2("16.4 Análisis crítico")
ac = [
    ("¿Por qué la existencia de un retorno calculado no basta para decidir una inversión?",
     "Porque el marco de decisión exige alternativas comparables, costo total, beneficio verificable, supuestos críticos, escenario conservador, mitigaciones y una definición clara de quién responde por el resultado; además, el documento señala como pendientes el valor actual neto y los riesgos y beneficios que no se monetizan."),
    ("¿Qué problema surge al usar el caso de negocio para defender una solución favorita y cómo se corrige?",
     "Sesga la decisión. Se corrige comparando opciones reales y la opción de seguir igual, con criterios comunes."),
    ("¿Por qué la aprobación del caso no garantiza el resultado del proyecto?",
     "Porque el caso sustenta la decisión, no la ejecución; los beneficios dependen de la calidad del análisis y del seguimiento posterior, y el método puede quedar obsoleto."),
    ("¿Cómo se relacionan los destinatarios del caso con el principio de responsabilidad por resultados?",
     "El patrocinador responde por el valor, Finanzas valida cifras y supuestos, gerencia decide y los especialistas aportan evidencia; la ventaja del método es asignar dueños e indicadores a los beneficios."),
    ("¿Qué limitaciones del método presentado pueden afectar la validez de un ROI simple a tres años?",
     "El supuesto optimista, los flujos constantes, la ausencia de descuento, impuestos, financiación y valor residual, y la exclusión de riesgos y beneficios no monetizados."),
]
for idx, (q, ans) in enumerate(ac, 1):
    para(f"{idx}. {q}", bold=True)
    para(f"Elementos esperados en la respuesta: {ans}", italic=True, size=9)

# ---------------------------------------------------------------- 19
h1("Conclusiones")
para("El caso de negocio es un instrumento de decisión, no de ejecución. Su valor académico y práctico reside en obligar a medir el problema, explicitar el costo de seguir igual, comparar alternativas bajo criterios comunes, distinguir datos de estimaciones y promesas, cuantificar el retorno con fórmulas declaradas y asignar responsables e indicadores para contrastar después lo prometido con lo obtenido.")
para("La evaluación de un caso de negocio debe centrarse en la integridad de los cinco elementos esenciales, en la coherencia de las cuatro funciones, en la corrección de las expresiones de flujo neto, payback y ROI simple a tres años, y en la capacidad de reconocer las limitaciones del método. La aprobación es solo una de las cuatro salidas posibles y no constituye garantía de resultados.")
para("La matriz de trazabilidad incluida como anexo demuestra que todos los contenidos de esta guía proceden del marco teórico del documento fuente. Ninguna cifra, caso, ejemplo o escenario ilustrativo del material original fue utilizado para construir definiciones, conclusiones, rúbricas o preguntas.")

# ---------------------------------------------------------------- anexo
doc.add_paragraph().add_run().add_break(WD_BREAK.PAGE)
h1("Anexo A. Matriz de trazabilidad")
para("Este anexo cumple el requisito de demostrar el origen de cada concepto, criterio o requisito incluido en la guía. La referencia se expresa en número de página del PDF fuente y, cuando procede, en el título de la sección original.")

h2("A.1 Regla de exclusión")
table(
    ["Rango de páginas", "Contenido", "Tratamiento"],
    [
        ["1–7 y 13", "Marco teórico y criterios de decisión.", "Incluido en la guía."],
        ["8–12", "Ejemplos prácticos 1, 2 y 3 y su comparación.", "Excluido por completo."],
        ["14–23", "Caso completo ficticio, pasos 1 a 9.", "Excluido por completo."],
    ],
    widths=[3.5, 7.5, 5.5],
)

h2("A.2 Correspondencia concepto → fuente")
trace = [
    ["T-01", "Definición de caso de negocio", "p. 2 · Qué es un business case y qué hace"],
    ["T-02", "Función plantear y costo de seguir igual", "p. 2 · Función 01"],
    ["T-03", "Función comparar e inclusión de la situación actual", "p. 2 · Función 02"],
    ["T-04", "Función recomendar y solicitud de recursos", "p. 2 · Función 03"],
    ["T-05", "Función dar seguimiento", "p. 2 · Función 04"],
    ["T-06", "Caso de negocio vs. plan de proyecto", "p. 2 · cierre"],
    ["T-07", "Gerencia o comité", "p. 3 · Para quién va dirigido"],
    ["T-08", "Finanzas", "p. 3 · Para quién va dirigido"],
    ["T-09", "Área solicitante y patrocinador", "p. 3 · Para quién va dirigido"],
    ["T-10", "Operaciones, TI y compras", "p. 3 · Para quién va dirigido"],
    ["T-11", "Dueño del caso y aporte de evidencia", "p. 3 · cierre"],
    ["T-12", "Elemento estratégico", "p. 4 · Los cinco elementos esenciales"],
    ["T-13", "Elemento económico", "p. 4 · Los cinco elementos esenciales"],
    ["T-14", "Elemento comercial", "p. 4 · Los cinco elementos esenciales"],
    ["T-15", "Elemento financiero", "p. 4 · Los cinco elementos esenciales"],
    ["T-16", "Elemento de gestión", "p. 4 · Los cinco elementos esenciales"],
    ["T-17", "Resumen ejecutivo", "p. 4 · cierre"],
    ["T-18", "Mejor uso del presupuesto", "p. 5 · Beneficios y ventajas"],
    ["T-19", "Comparación transparente", "p. 5 · Beneficios y ventajas"],
    ["T-20", "Menor exposición a sorpresas", "p. 5 · Beneficios y ventajas"],
    ["T-21", "Supuestos verificables", "p. 5 · Beneficios y ventajas"],
    ["T-22", "Responsabilidad por resultados", "p. 5 · Beneficios y ventajas"],
    ["T-23", "Decisiones revisables", "p. 5 · Beneficios y ventajas"],
    ["T-24", "Condición de los beneficios", "p. 5 · cierre"],
    ["T-25", "Limitación: tiempo y datos", "p. 6 · Desventajas y límites"],
    ["T-26", "Limitación: supuestos", "p. 6 · Desventajas y límites"],
    ["T-27", "Limitación: sesgo", "p. 6 · Desventajas y límites"],
    ["T-28", "Limitación: obsolescencia", "p. 6 · Desventajas y límites"],
    ["T-29", "Aprobación ≠ resultado", "p. 6 · cierre"],
    ["T-30", "Flujo neto anual", "p. 7 · Cómo se evalúa la inversión"],
    ["T-31", "Recuperación simple (payback)", "p. 7 · Cómo se evalúa la inversión"],
    ["T-32", "ROI simple a 3 años", "p. 7 · Cómo se evalúa la inversión"],
    ["T-33", "VAN y beneficios no monetizados", "p. 7 · Qué falta considerar"],
    ["T-34", "Supuestos de simplificación", "p. 7 · Cómo se evalúa la inversión"],
    ["T-35", "Recomendación sustentada y recursos", "p. 13 · Un business case listo para decidir"],
    ["T-36", "¿Por qué actuar?", "p. 13 · Un business case listo para decidir"],
    ["T-37", "¿Qué opción conviene?", "p. 13 · Un business case listo para decidir"],
    ["T-38", "¿Qué puede fallar?", "p. 13 · Un business case listo para decidir"],
    ["T-39", "¿Quién responde por el resultado?", "p. 13 · Un business case listo para decidir"],
    ["T-40", "Opciones de decisión", "p. 13 · cierre"],
]
table(["ID", "Concepto o requisito", "Sección del PDF fuente"], trace, widths=[1.6, 7.4, 7.5], font_size=8)

h2("A.3 Declaración de ausencia de conocimiento externo")
bullet("Las fórmulas, definiciones y criterios reproducen el contenido de las páginas 2–7 y 13 del documento fuente.")
bullet("No se incorporaron marcos, métodos ni indicadores ajenos al texto original.")
bullet("La mención al valor actual neto proviene exclusivamente de la página 7 y se presenta como aspecto pendiente.")
bullet("Ninguna cifra, nombre, plazo o meta de las páginas 8–12 y 14–23 se utilizó en la guía.")

doc.save(OUT)
print("SAVED", OUT)
