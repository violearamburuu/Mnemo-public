# Deep Learning

## ¿Qué es deep learning?

La rama del ML que usa **redes neuronales con muchas capas ocultas** para aprender directamente de los datos. Las primeras capas detectan patrones simples y las siguientes los combinan en patrones cada vez más abstractos.

Lo que lo diferencia del ML "clásico" es que **las features no se diseñan a mano**: la red aprende qué representaciones le sirven, ajusta sus pesos con backpropagation y usa gradient descent para minimizar una función de pérdida.

# Redes neuronales

## La neurona

1. Suma ponderada de las entradas más un bias: $z = b + x_1w_1 + x_2w_2 + \dots$ (igual que la regresión lineal).
2. Función de activación: $a = \sigma(z)$.

Si $\sigma$ es la sigmoide, la neurona es exactamente una regresión logística: $\hat y = \sigma(x^Tw + b)$.

**Ejemplo numérico:** $x = (2, 1)$, $w = (0.5, -1)$, $b = 0.5$ → $z = 0.5 + 1 - 1 = 0.5$. Con sigmoide, $a = \sigma(0.5) \approx 0.62$. Con ReLU, $a = \max(0, 0.5) = 0.5$.

## Capas

- **Capa de entrada:** los datos ($x_1 \dots x_4$). No calcula nada.
- **Capas ocultas:** varias neuronas; cada una mira todas las entradas con sus propios pesos y aprende a detectar un "patrón" distinto.
- **Capa de salida:** toma lo que calcularon las ocultas y da la predicción $\hat y$.

La salida de una capa es la entrada de la siguiente, por eso la fórmula final queda "anidada".

**¿Para qué sirven las capas ocultas?** Una regresión logística sola separa con una recta (o un plano). Las capas ocultas transforman los datos en una nueva representación ($a^1_1, a^1_2$) que la salida sí puede separar. La red aprende sola qué features le sirven.

## Cantidad de parámetros (pregunta de parcial)

Red de ejemplo: 4 entradas → capa oculta de 2 neuronas → 1 salida. Tiene **13 parámetros entrenables**:

| Capa | Pesos | Biases | Total |
| --- | --- | --- | --- |
| Capa 1 (4 entradas → 2 neuronas) | 4 × 2 = 8 | 2 | 10 |
| Capa 2 (2 neuronas → 1 salida) | 2 × 1 = 2 | 1 | 3 |
| **Total** | 10 | 3 | **13** |

Regla para una capa densa:

**parámetros = (entradas × neuronas) + neuronas**

Un peso por cada flecha y un bias por neurona. Las entradas no cuentan (son datos) ni las activaciones (se calculan).

Despejando la cantidad de entradas $D$ si se conocen los parámetros:

$$
\text{params capa 1} = D \cdot K_1 + K_1 = K_1(D + 1) \quad\Rightarrow\quad D = \frac{\text{params capa 1}}{K_1} - 1
$$

Con 13 parámetros, $K_1 = 2$ y $K_2 = 1$: la capa 2 tiene $2 \cdot 1 + 1 = 3$; a la capa 1 le quedan 10; $D = 10/2 - 1 = $ **4 inputs**.

**¿Cómo aumentar la complejidad de la red?** Agregando capas o agregando neuronas por capa.

# Representación

## Representación

**Los mismos datos se pueden describir de distintas maneras, y según cómo, el problema puede ser fácil o imposible.**

Ejemplo: una clase forma un círculo chico en el centro y la otra un anillo alrededor.

- **Coordenadas cartesianas (x, y):** no se separan con una recta; un modelo lineal falla.
- **Coordenadas polares (r, θ):** el círculo tiene r chico y el anillo r grande; una línea vertical en r las separa perfecto.

Los datos no cambiaron, cambió la **representación**. En ML clásico uno elige la representación a mano (feature engineering). En una red, las capas ocultas la **aprenden solas**: **representation learning**.

## Representación composicional

¿Por qué *muchas* capas? Pasar de "millones de píxeles" a "esto es un auto" de una vez es demasiado complicado. Deep learning lo **parte en pasos simples encadenados**:

| Capa | Qué "ve" |
| --- | --- |
| Entrada | Píxeles |
| 1.ª oculta | Bordes |
| 2.ª oculta | Esquinas y contornos |
| 3.ª oculta | Partes de objetos (ruedas, ojos) |
| Salida | Qué objeto es |

Es **composicional** porque cada concepto se arma combinando conceptos más simples de la capa anterior. Nadie le dice a la red "buscá bordes": lo descubre porque le sirve para reducir el error.

## Cómo encaja todo

De menos a más cosas aprendidas por la máquina:

- **Sistemas basados en reglas:** el programa entero lo escribe una persona.
- **ML clásico:** la persona diseña las features; el modelo aprende el mapeo features → salida.
- **Representation learning:** el modelo aprende también las features.
- **Deep learning:** el modelo aprende features simples y, a partir de ellas, varias capas de features cada vez más abstractas.

# Perceptrón

Misma cuenta, cambia la activación del final:

- **Regresión lineal:** $\hat y = x^Tw + b$ → un número.
- **Regresión logística:** $\hat y = \text{sigmoide}(x^Tw + b)$ → probabilidad entre 0 y 1.
- **Perceptrón:** $\hat y = \text{signo}(x^Tw + b)$ → −1 o +1.

En $\hat y = \text{signo}(x^Tw + b)$: $x$ son las entradas, $w$ los pesos (se aprenden), $x^Tw$ la suma ponderada, $b$ el bias (corre el umbral, se aprende), signo da +1 si el resultado es ≥ 0 y −1 si no.

## Funciones de activación

$\hat y = A(x^Tw + b)$. Según $A$: identidad → regresión lineal; sigmoide → regresión logística; signo → perceptrón.

El bias se suele dibujar como el peso $b$ de una entrada que siempre vale 1.

| Función | Fórmula | Rango |
| --- | --- | --- |
| Identidad | $z$ | $(-\infty, \infty)$ |
| Sigmoide | $\frac{1}{1 + e^{-z}}$ | $(0, 1)$ |
| Tanh | $\frac{e^z - e^{-z}}{e^z + e^{-z}}$ | $(-1, 1)$ |
| ReLU | $\max(0, z)$ | $[0, \infty)$ |
| Signo | +1 si $z \ge 0$, −1 si no | $\{-1, +1\}$ |
| Softmax (salida multiclase) | $\frac{e^{z_k}}{\sum_j e^{z_j}}$ | $(0, 1)$, suman 1 |

- **ReLU:** la más usada en **capas ocultas**. Para $z > 0$ su derivada es 1, el gradiente no se achica. Casi no se usa en la salida (no está acotada).
- **Tanh:** como la sigmoide pero de −1 a 1, centrada en 0. Mejor que la sigmoide en capas ocultas, aunque también se aplana en los extremos.
- **Signo:** solo en el perceptrón clásico. **No se usa en redes**: su derivada es 0 en todos lados y no se puede entrenar con backprop.
- **Sigmoide:** en la **salida** para clasificación binaria (da probabilidad). En capas ocultas se evita por el **vanishing gradient**: con $z$ muy grande o muy chico su derivada es casi 0, y en backprop esas derivadas se multiplican capa tras capa hasta que el gradiente casi desaparece y las primeras capas no aprenden.

**¿Para qué sirven las activaciones?** Dan **no linealidad**. Sin ellas, todas las capas se simplifican a una sola cuenta lineal y la red equivale a una regresión lineal, tenga las capas que tenga.

# Entrenamiento

## Descenso por gradiente

El **gradiente** es el vector de derivadas parciales de la loss respecto a cada peso:

$$
\nabla L = \left(\frac{\partial L}{\partial w_1}, \frac{\partial L}{\partial w_2}, \dots, \frac{\partial L}{\partial b}\right)
$$

Cada componente dice cuánto cambia el error si muevo un poquito ese peso, y para qué lado. Derivada positiva → conviene bajar el peso; negativa → subirlo; grande → ese peso influye mucho. El gradiente apunta hacia donde el error **sube más rápido**, así que se va en la dirección contraria:

$$
w \leftarrow w - \eta \cdot \nabla L
$$

($\eta$ = learning rate, el tamaño del paso.)

1. Pesos al azar.
2. Calcular la loss.
3. Calcular el gradiente.
4. Mover cada peso en la dirección contraria: $w \leftarrow w - \eta \nabla L$.
5. Repetir hasta que el error deja de bajar.

**Learning rate y mínimos locales:** un **mínimo local** es un pozo con gradiente 0 que no es el más bajo (el **mínimo global**).

- $\eta$ chico: pasos cortos, puede quedar atrapado en un mínimo local y es lento.
- $\eta$ más grande: puede saltar pozos chicos.
- $\eta$ demasiado grande: rebota sin estabilizarse (diverge).

## Épocas, batches y early stopping

1. Pesos al azar.
2. **Para cada época:**
   - **Para cada batch:** calcular la loss del batch, el gradiente (con backprop) y actualizar $w \leftarrow w - \eta\nabla L$.
   - Al terminar la época, medir el error en **validación**. Si no mejora en varias épocas seguidas, **cortar** (early stopping).

- **Batch:** un pedazo de los datos; después de cada uno se actualizan los pesos.
- **Época:** recorrer todos los datos una vez.

## Variantes del descenso por gradiente

| Variante | Datos por paso | Ventajas | Desventajas |
| --- | --- | --- | --- |
| **Batch** (completo) | Todos | Gradiente exacto, estable | Muy lento con muchos datos |
| **Estocástico (SGD)** | 1 dato | Muchas actualizaciones, rápido | Camino muy ruidoso |
| **Mini-batch** | Un grupo (32, 64, 128) | Equilibrio; aprovecha la GPU | Hay que elegir el tamaño |

Con N datos y batches de tamaño B, una época tiene N/B iteraciones (1000 datos con batch 100 → 10 actualizaciones por época).

**Optimizadores:** **Momentum** acumula la dirección de los pasos anteriores; **Adam** adapta el learning rate de cada peso. Adam es el default casi siempre.

## Backpropagation

Método para **calcular el gradiente** en una red de muchas capas:

1. **Forward:** pasar el dato por la red y obtener $\hat y$.
2. Calcular la **loss** comparando $\hat y$ con $y$.
3. **Backward:** recorrer la red **al revés**, calculando la derivada de la loss respecto a cada peso con la **regla de la cadena** (la red es una función anidada).

Se hace hacia atrás porque los pesos de las últimas capas afectan al error directamente y los de las primeras *a través* de las siguientes; así cada capa reutiliza lo calculado y no se repiten cuentas.

Backprop **calcula** el gradiente; el **descenso por gradiente** lo **usa** para actualizar los pesos.

## Funciones de pérdida

| Caso | Loss | Activación de salida |
| --- | --- | --- |
| Regresión | **MSE**: promedio de $(y - \hat y)^2$ | Identidad |
| Regresión con outliers | **MAE**: promedio de $\lvert y - \hat y \rvert$ | Identidad |
| Clasificación binaria | **Binary cross-entropy**: $-[y\log\hat y + (1-y)\log(1-\hat y)]$ | Sigmoide |
| Clasificación multiclase | **Categorical cross-entropy**: $-\sum_k y_k \log \hat y_k$ | Softmax |

> ‼️ Cada loss va con una activación de salida porque **la activación define qué tipo de valor da la red** y **la loss tiene que medir el error de ese tipo de valor**. Además, en esas combinaciones el gradiente en la salida queda simplemente $\frac{\partial L}{\partial z} = \hat y - y$: simple, estable y no se achica. Si se mezcla mal (sigmoide con MSE), el gradiente se multiplica por la derivada de la sigmoide, casi 0 en los extremos, y el modelo aprende muy lento justo cuando más se equivoca.

# Capa densa

Una **capa densa** (fully connected) conecta **cada neurona con todas las entradas** de la capa anterior.

$$
D(X) = A(XW + b)
$$

- $X$: entradas (N datos × D features).
- $W$: pesos (D entradas × K neuronas), una columna por neurona.
- $b$: un bias por neurona.
- $A$: la activación.

Es **K perceptrones en paralelo**; apilando varias capas densas se obtiene un **MLP**.

# Multi-layer Perceptron (MLP)

Red de **varias capas densas apiladas**: entrada → densa → densa → … → salida.

- Todas las capas son **densas**.
- Usa **activaciones no lineales** en las ocultas (ReLU). Sin ellas sería un modelo lineal.
- Se entrena con **backprop + descenso por gradiente**.

A diferencia de un perceptrón solo, un MLP **resuelve problemas no lineales** (XOR, círculo y anillo).

**El problema XOR:**

| x₁ | x₂ | XOR |
| --- | --- | --- |
| 0 | 0 | 0 |
| 0 | 1 | 1 |
| 1 | 0 | 1 |
| 1 | 1 | 0 |

Los 1 quedan en (0,1) y (1,0) y los 0 en (0,0) y (1,1): **ninguna recta** los separa. Un MLP con 2 neuronas ocultas lo resuelve: una aprende algo como **OR**, otra algo como **AND**, y la salida combina **OR pero no AND** = XOR. La capa oculta transforma los datos a un espacio donde sí se separan con una recta.

# Clasificación multiclase

Elegir **una clase entre K** (perro, gato, pájaro → K = 3).

- Loss: **categorical cross-entropy (CCE)**.
- Activación de salida: **softmax**.

**Salida:** K neuronas, una por clase. Softmax las convierte en probabilidades que **suman 1**: $\hat y_k = \frac{e^{z_k}}{\sum_j e^{z_j}}$. Ejemplo: $z = (2, 1, 0)$ → $e^2 \approx 7.39$, $e^1 \approx 2.72$, $e^0 = 1$, suma 11.11 → $\hat y \approx (0.67, 0.24, 0.09)$.

**Respuesta correcta:** en **one-hot** (gato → $y = (0, 1, 0)$).

**CCE:** $L = -\sum_k y_k \log \hat y_k$. Como $y$ tiene un solo 1:

**L = −log(probabilidad que la red le dio a la clase correcta)**

Si la red da $\hat y = (0.7, 0.2, 0.1)$ y la clase correcta es gato: $L = -\log 0.2 \approx 1.61$. Con 0.9 sería $\approx 0.1$; con 0.01, $\approx 4.6$. CCE castiga mucho darle poca probabilidad a la clase correcta.

## Clasificación binaria

- **Opción 1:** 1 neurona + sigmoide + binary cross-entropy. Salida $p = P(\text{clase }1)$. La más usada.
- **Opción 2:** 2 neuronas + softmax + categorical cross-entropy, con la etiqueta en one-hot.

# Overfitting y regularización en redes

Las redes tienen muchísimos parámetros y sobreajustan con facilidad:

- **Early stopping:** cortar cuando la validación deja de mejorar.
- **L2** (*weight decay*): sumar $\alpha\sum w^2$ a la loss, como en Ridge.
- **Dropout:** en cada paso de entrenamiento se "apaga" al azar una proporción de neuronas (p. ej. 20 %); la red no depende de ninguna en particular. Al predecir se usan todas.
- **Más datos** o *data augmentation*.
- **Red más chica.**

**Inicialización:** pesos chicos al azar, no todos en 0. Si arrancaran iguales, todas las neuronas de una capa calcularían lo mismo y nunca se diferenciarían.

**Escalado:** estandarizar las entradas (media 0, desvío 1); si no, el gradiente queda desbalanceado y el entrenamiento es lento e inestable.

# En código (Keras)

```py
from tensorflow import keras
from tensorflow.keras import layers

model = keras.Sequential([
    keras.Input(shape=(4,)),                   # D = 4 inputs
    layers.Dense(2, activation="relu"),        # hidden layer: 4*2 + 2 = 10 params
    layers.Dense(1, activation="sigmoid"),     # output: 2*1 + 1 = 3 params
])
model.summary()                                # total: 13 trainable params

model.compile(optimizer="adam", loss="binary_crossentropy", metrics=["accuracy"])

early_stop = keras.callbacks.EarlyStopping(patience=5, restore_best_weights=True)
model.fit(X_train, y_train, epochs=100, batch_size=32,
          validation_split=0.2, callbacks=[early_stop])
```

Multiclase con K clases: `layers.Dense(K, activation="softmax")` y loss `"categorical_crossentropy"` (o `"sparse_categorical_crossentropy"` con etiquetas enteras). Regresión: `layers.Dense(1)` sin activación y loss `"mse"`.

> 💡 **Para recordar:** una red es una composición de capas densas $A(XW + b)$ con activaciones no lineales. Se entrena con backprop (calcula el gradiente) + descenso por gradiente (actualiza los pesos), por mini-batches durante varias épocas, cortando con early stopping. Activación de salida y loss van de a pares: identidad + MSE (regresión), sigmoide + BCE (binaria), softmax + CCE (multiclase).
