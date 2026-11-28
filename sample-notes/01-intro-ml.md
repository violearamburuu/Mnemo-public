# Introducción a Machine Learning

> Machine learning is a field of study in artificial intelligence concerned with the development and study of statistical algorithms that can learn from data and generalize to unseen data and thus perform tasks without explicit instructions.

El Machine Learning es una rama de la inteligencia artificial → la inteligencia es la parte computacional de la habilidad de lograr cosas → el aprendizaje es un aspecto clave de la inteligencia, e involucra:

- **Memorización**: para aprender hay que recordar.
- **Generalización**: no sirve memorizar resultados si no se puede generalizar.

Mientras más memorización, menos generalización. Cuando un modelo se vuelve demasiado bueno en algo muy específico, se vuelve peor en cualquier cosa que sea distinta.

- **Representación**: la máquina entiende ciertos formatos mejor que otros. Ejemplo: operar con números normales vs. operar con números romanos.

Un **aprendiz** es un algoritmo que calcula una función a partir de un input y un output. Es aproximada, ya que puede haber errores en los datos o datos insuficientes.

## Definición (Tom Mitchell, 1997)

Una máquina aprende respecto a una tarea particular T, métrica de desempeño P y tipo de experiencia E, si el sistema mejora de forma fiable su rendimiento P en la tarea T, siguiendo la experiencia E.

**Ejemplo — filtro de spam:**

- **T (tarea):** clasificar cada mail como spam / no spam.
- **P (desempeño):** porcentaje de mails bien clasificados.
- **E (experiencia):** un conjunto de mails que el usuario ya marcó como spam o no spam.

Si al darle más mails etiquetados (más E) el porcentaje de aciertos (P) sube, el sistema está aprendiendo.

**Programación tradicional vs ML:** en la programación tradicional uno escribe las reglas (datos + reglas → respuestas). En ML se le dan datos y respuestas, y el algoritmo encuentra las reglas (datos + respuestas → reglas/modelo). Conviene usar ML cuando las reglas son muy difíciles de escribir a mano (reconocer una cara), cambian con el tiempo (spam) o hay muchísimos datos.

## Participantes y roles

- **Activo:** el learner aprende haciendo preguntas a un teacher.
- **Pasivo:** el learner aprende de ejemplos que no son elegidos.
- **Refuerzo:** el learner aprende guiado por recompensas y castigos.

## Tipos de aprendizaje

### Según cuándo ocurre

- **Online:** el modelo aprende de sus usos en tiempo real, de forma incremental (online con memoria limitada).
- **Offline:** el modelo no aprende cuando se usa, sino que usa todos los datos a la vez.
- **Combinado.**

### Según los datos disponibles y la pregunta a responder

- **Supervisado:** se usan etiquetas.
  - Input space: atributos, características, variables predictoras, features.
  - Output space: etiquetas, targets, respuestas.
  - La muestra es un conjunto de ejemplos de la forma (atributos, etiqueta).
  - Objetivo: predecir la etiqueta a partir de los atributos.
  - Ejemplos: clasificación de imágenes, predicción de precios.
- **No supervisado:** los datos no están etiquetados.
  - La muestra es un conjunto de ejemplos de la forma (atributos).
  - Objetivo: inventar una etiqueta dados los atributos.
  - Se usa una similaridad para agrupar observaciones.
  - Ejemplos: segmentación de mercado (clustering), identificación de comunidades, reducción de dimensionalidad, detección de anomalías.
- **Semi-supervisado:** pocos datos etiquetados y muchos sin etiquetar (etiquetar es caro).
- **Por refuerzo:** no hay etiquetas, sino recompensas y castigos según las acciones que toma un agente (juegos, robótica).

### Tipos de aprendizaje supervisado

El objetivo es construir una hipótesis o modelo que predice una etiqueta para cualquier input.

- **Regresión:** los targets son números reales (int o float). Ej: predecir el precio de un apartamento.
- **Clasificación:** los targets son clases (categorías, por ejemplo strings). Puede ser binaria (spam / no spam) o multiclase (perro / gato / pájaro).

> 💡 El tipo de dato no siempre decide: si el target es "cantidad de estrellas de 1 a 5" se puede tratar como regresión (número) o como clasificación (5 clases). La pregunta es si tiene sentido hablar de "qué tan lejos" quedó la predicción.

### Según el tipo de hipótesis

- **Exacto:** se construye una hipótesis que es siempre cierta, por ejemplo resultados matemáticos.
- **Estadístico:** se aprende de muestras (distribución desconocida).
  - Como los datos son ruidosos o incompletos, la hipótesis que se construye no va a ser perfecta: va a cometer errores.
  - La **función de pérdida** penaliza el error cometido por una hipótesis inexacta.
  - El objetivo práctico es minimizar el **costo empírico**, o sea, hacerlo lo mejor posible ("best effort") sobre los datos de entrenamiento que se tienen.
  - **Generalización:** se monitorea el costo en datos no vistos.

> En el curso se usa específicamente aprendizaje **estadístico, pasivo, offline, supervisado**, de **clasificación y regresión**.

## Áreas de aplicación de ML

- **Computer vision** (el input es una imagen): detección y clasificación de objetos, reconocimiento, sistemas de vigilancia.
- **Procesamiento del lenguaje natural (NLP)** (el input es texto): traducción automática, generación de texto, análisis de sentimiento, asistentes virtuales y chatbots.
- **Recomendaciones y personalización:** sistemas de recomendación, publicidad dirigida.
- **Otras:** medicina (diagnóstico a partir de imágenes, predicción de riesgo), finanzas (detección de fraude, scoring crediticio), industria (mantenimiento predictivo, control de calidad), telecomunicaciones (predicción de churn).

## IA, ML y Deep Learning

- **Inteligencia artificial:** el campo general de hacer que las máquinas resuelvan tareas que requieren "inteligencia". Incluye sistemas basados en reglas escritas a mano.
- **Machine learning:** subconjunto de la IA donde el sistema aprende a partir de datos en vez de reglas explícitas.
- **Deep learning:** subconjunto del ML que usa redes neuronales con muchas capas y aprende sus propias representaciones de los datos (ver `09-deep-learning.md`).

## Flujo típico de un proyecto de ML

1. Definir el problema: qué se quiere predecir (target) y con qué datos (atributos). ¿Es regresión o clasificación?
2. Conseguir y explorar los datos (EDA).
3. Preprocesar: limpiar datos faltantes, codificar variables categóricas, escalar.
4. Separar los datos en entrenamiento, validación y test.
5. Elegir el sesgo inductivo (tipo de modelo) y la función de pérdida, y entrenar (`.fit`).
6. Evaluar en validación y ajustar hiperparámetros.
7. Evaluar una sola vez en test y usar el modelo para predecir (`.predict`).

> 💡 **Para recordar:** aprender no es memorizar. El objetivo de un modelo es **generalizar**, o sea funcionar bien con datos que nunca vio. Por eso se mide el error en datos que no se usaron para entrenar.
