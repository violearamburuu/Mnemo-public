# NLP — Procesamiento del Lenguaje Natural

## ¿Qué es NLP?

El área que busca que las computadoras puedan **entender, procesar y generar lenguaje humano**. Está en la intersección entre IA, machine learning, deep learning y lingüística.

**Aplicaciones:** análisis de sentimiento, traducción automática, question answering, resumen de textos, clasificación de textos (spam / no spam), text-to-speech y reconocimiento de voz.

## ¿Por qué es difícil?

- **Ambigüedad:** una frase puede tener varias interpretaciones según el contexto ("Take your clothes off" dicho por un médico, un ladrón o una madre antes del baño).
- **Sinónimos:** palabras distintas con el mismo significado (cultura, civilización, refinamiento).
- **Dependencia del contexto:** el significado puede depender de palabras lejanas. En "I voted for Nader because he was most aligned with my values, she said", *he* es Nader y *my* es *she*.

## Enfoque del curso

Los modelos de ML trabajan con números, no con texto:

**texto → preprocesamiento (limpiar y normalizar) → vectorización (convertir en números) → modelo**

## Extracción de features: one-hot encoding

Para variables categóricas, una columna por categoría:

| barrio |
| --- |
| pocitos |
| centro |
| cordon |

→ OHE →

| barrio_pocitos | barrio_centro | barrio_cordon |
| --- | --- | --- |
| 1 | 0 | 0 |
| 0 | 1 | 0 |
| 0 | 0 | 1 |

# Preprocesamiento

Pasos (cuáles aplicar **depende de la tarea**):

1. Normalización
2. Tokenización: la parte más atómica del input
3. Remoción de stop words: conectores, pronombres
4. Reducción a la raíz: unificar tokens (lematización o stemming)

## Normalización

"Limpiar" el texto para que variantes de lo mismo queden iguales: minúsculas ("Perro" = "perro"), sacar puntuación, tildes, números, URLs o HTML. En análisis de sentimiento, "!!!" o un emoji pueden ser informativos, así que depende.

## Tokenización

Dividir el texto en **tokens** (normalmente palabras y signos de puntuación).

- Entrada: "Los perros son animales muy leales y se llevan bien con las personas."
- Salida: [Los, perros, son, animales, muy, leales, y, se, llevan, bien, con, las, personas, .]

## Remoción de stop words

Palabras muy comunes que aportan poca información (artículos, conectores, pronombres): "los", "son", "y", "se", "con", "las".

- Salida: [perros, animales, muy, leales, llevan, bien, personas]

Depende de la tarea: en análisis de sentimiento, sacar "no" puede cambiar todo el significado.

## Reducción a la raíz

La **flexión** hace que una palabra tome distintas formas (change, changes, changing, changed). Reducir a la raíz **unifica** esas formas.

|  | Stemming | Lematización |
| --- | --- | --- |
| Qué hace | Recorta a una raíz | Lleva a la forma base del diccionario (lema) |
| ¿Raíz es palabra real? | No necesariamente | Sí |
| ¿Usa contexto? | No, reglas fijas | Sí |
| Velocidad | Rápido | Más lento |
| Cuándo | Importan simplicidad y velocidad | Importa que las palabras sean válidas |

| Original | Stemming | Lematización |
| --- | --- | --- |
| Dancing, dancer, danced | danc, dancer, danc | dance, dancer, dance |
| Organization, organizational, organized | organ, organ, organ | organization, organizational, organize |
| Happiness, happier, happiest | happi, happier, happiest | happiness, happy, happy |

# Vectorización

## Bag of Words (BoW)

Matriz donde cada **fila** es un documento, cada **columna** una palabra del vocabulario y cada celda **cuántas veces aparece**.

- d₁: "The quick brown fox jumped over the lazy dog."
- d₂: "The dog hunts a fox."

|  | the | quick | brown | fox | jumped | over | lazy | dog | hunts | a |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| d₁ | 2 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | 0 | 0 |
| d₂ | 1 | 0 | 0 | 1 | 0 | 0 | 0 | 1 | 1 | 1 |

**Limitaciones:** ignora el **orden** ("el perro mordió al hombre" = "el hombre mordió al perro"), y las palabras muy comunes pesan mucho sin decir nada.

BoW es aplicar one-hot a cada palabra y sumar los vectores del documento. **Variante binaria:** 1 si aparece, 0 si no.

### N-gramas

Para recuperar algo del orden se cuentan también secuencias de n palabras. En "no me gustó", los **bigramas** son "no me" y "me gustó". El vocabulario crece muchísimo.

## TF-IDF

Más peso a las palabras **importantes** de cada documento.

- **TF:** $\text{tf}(t, d) = \frac{\text{veces que aparece } t \text{ en } d}{\text{total de palabras en } d}$
- **IDF:** $\text{idf}(t) = \log\frac{\text{cantidad de documentos}}{\text{documentos que contienen } t}$
- **TF-IDF** $= \text{tf} \cdot \text{idf}$

Una palabra en **todos** los documentos tiene idf $= \log 1 = 0$. Pesan más las **frecuentes en un documento pero raras en el resto**.

**Ejemplo de clase:** corpus de 4 frases ("This is the first document.", "This document is the second document.", "And this is the third one.", "Is this the first document?"). "this", "is" y "the" están en las 4 → TF-IDF 0. "second", "third", "one" están en una sola → peso más alto.

Cuenta para el documento 2 (6 palabras), con logaritmo natural:

| Palabra | tf | Documentos que la tienen | idf | TF-IDF |
| --- | --- | --- | --- | --- |
| document | 2/6 = 0.33 | 3 de 4 | ln(4/3) = 0.29 | 0.10 |
| second | 1/6 = 0.17 | 1 de 4 | ln(4) = 1.39 | 0.23 |
| this | 1/6 = 0.17 | 4 de 4 | ln(1) = 0 | 0 |

> ⚠️ `TfidfVectorizer` de sklearn usa idf suavizado, $\ln\frac{1 + N}{1 + \text{df}(t)} + 1$, y normaliza cada vector a largo 1. Por eso los números no coinciden exactamente con la fórmula de clase, y las palabras presentes en todos los documentos quedan con peso bajo pero no 0.

```py
from sklearn.feature_extraction.text import CountVectorizer, TfidfVectorizer

corpus = [
    "This is the first document.",
    "This document is the second document.",
    "And this is the third one.",
    "Is this the first document?",
]
bow = CountVectorizer(ngram_range=(1, 2))   # unigrams and bigrams
X_bow = bow.fit_transform(corpus)

tfidf = TfidfVectorizer(stop_words="english")
X_tfidf = tfidf.fit_transform(corpus)
print(tfidf.get_feature_names_out())
```

## Similitud coseno

Para comparar dos vectores (textos o palabras):

$$
\cos(u, v) = \frac{u \cdot v}{\lVert u \rVert \, \lVert v \rVert}
$$

1 = misma dirección (muy parecidos), 0 = perpendiculares (nada en común). No depende del largo del documento.

## Word embeddings

BoW y TF-IDF dan vectores **enormes y dispersos** y **no capturan significado** ("perro" y "can" tan distintos como "perro" y "avión").

Un **word embedding** representa cada palabra con un vector **denso y de pocas dimensiones** (100 o 300), donde palabras de significado parecido quedan **cerca**.

Las **direcciones** capturan relaciones: ir de "hombre" a "mujer" es la misma dirección que de "rey" a "reina" → **rey − hombre + mujer ≈ reina**. También relaciones sintácticas (big → bigger → biggest).

## Word2Vec

Mikolov et al. (2013), *Efficient Estimation of Word Representations in Vector Space*. **Aprende** los embeddings a partir de texto.

**Arquitectura:** red neuronal poco profunda.

- **Entrada:** la palabra en one-hot (tamaño del vocabulario).
- **Capa oculta:** lineal, de pocas neuronas (la dimensión del embedding). **Sus pesos son los embeddings.**
- **Salida:** softmax sobre el vocabulario.

**Dataset:** se desliza una **ventana de contexto** y se generan pares (palabra central, palabra de contexto). Con ventana = 1 en "This is the first document":

- centro "this" → (this, is)
- centro "is" → (is, this), (is, the)
- centro "the" → (the, is), (the, first)

Idea de fondo: **palabras en contextos parecidos tienen significados parecidos**.

|  | CBOW | Skip-gram |
| --- | --- | --- |
| Qué predice | La palabra central a partir del contexto | El contexto a partir de la palabra central |
| Velocidad | Más rápido | Más lento |
| Mejor con | Palabras frecuentes | Palabras raras y corpus chicos |

## Limitaciones de Word2Vec

- **Un solo vector por palabra:** "banco" (asiento) y "banco" (financiero) tienen el mismo embedding.
- **Palabras fuera del vocabulario:** no tienen vector.
- **Documentos:** hay que combinar vectores de palabras (p. ej. promediarlos), perdiendo el orden.

Los **embeddings contextuales** (BERT, LLMs, basados en *transformers*) generan un vector distinto según el contexto y pueden representar frases enteras.

## Resumen comparativo

|  | BoW | TF-IDF | Word embeddings |
| --- | --- | --- | --- |
| Representa | Cuántas veces aparece cada palabra | Qué tan característica es cada palabra | El significado de cada palabra |
| Vector | Largo y disperso | Largo y disperso | Corto y denso |
| ¿Sinónimos? | No | No | Sí |
| ¿Orden? | No (salvo n-gramas) | No (salvo n-gramas) | No (Word2Vec) |
| Se aprende con una red | No | No | Sí |

> 💡 **Para recordar:** texto → preprocesamiento (tokenizar, sacar stop words, reducir a la raíz) → vectorización → modelo. BoW cuenta palabras, TF-IDF las pondera según qué tan informativas son, y los embeddings (Word2Vec) capturan su significado.
