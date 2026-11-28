# Sesgo y Varianza

## El marco

Regresión con loss cuadrática. La relación entre $x$ e $y$ es estocástica:

$$
y = f(x) + \epsilon, \qquad \mathbb{E}[\epsilon \mid x] = 0
$$

donde $f(x) = \text{reg}(x) = \mathbb{E}[y \mid x]$ es la **predicción óptima**. Los datos son una muestra iid $y_i = f(x_i) + \epsilon_i$.

Idea clave: el modelo $h_T$ **depende del dataset $T$ que te tocó**. Con otra muestra saldría otro modelo. Sesgo y varianza describen cómo se comportan esos modelos si repitieras el entrenamiento con muestras distintas.

## Las tres componentes, fijado un $x$

**Predicción promedio:** $\bar h(x) = \mathbb{E}_T[h_T(x)]$.

**Sesgo:** qué tan lejos está la predicción promedio de la óptima.

$$
B(x) = \left(\bar h(x) - \text{reg}(x)\right)^2
$$

Error **sistemático**: aparece aunque tuvieras infinitas muestras, porque $\mathcal{H}$ no alcanza para representar a $f$.

**Varianza:** cuánto se mueven las predicciones de un dataset a otro.

$$
V(x) = \mathbb{E}_T\left[\left(h_T(x) - \bar h(x)\right)^2\right]
$$

Mide la **inestabilidad**.

**Error irreducible:** el ruido.

$$
N(x) = \text{var}(y \mid x)
$$

Ningún modelo lo baja, ni siquiera $\text{reg}(x)$.

## La descomposición

$$
\underbrace{\mathbb{E}_{T,y}\left[(h_T(x) - y)^2\right]}_{\text{MSE}(x)} = \underbrace{B(x)}_{\text{sesgo}} + \underbrace{V(x)}_{\text{varianza}} + \underbrace{N(x)}_{\text{ruido}}
$$

Para el error total se promedia sobre $x$: $\text{MSE} = \mathbb{E}_x[B] + \mathbb{E}_x[V] + \mathbb{E}_x[N]$.

**Ojo con el nombre:** este "sesgo" no es lo mismo que el "sesgo inductivo" $\mathcal{H}$, aunque están relacionados: un sesgo inductivo muy restrictivo (rectas) suele producir sesgo alto.

## La analogía del tablero de tiro

El centro es $\text{reg}(x)$ y cada tiro es un modelo entrenado con una muestra distinta.

|  | Varianza baja | Varianza alta |
| --- | --- | --- |
| **Sesgo bajo** | Agrupados en el centro (ideal) | Dispersos alrededor del centro |
| **Sesgo alto** | Agrupados lejos del centro | Dispersos y descentrados |

## Ejemplos de las diapositivas

$f(x)$ cuadrática, modelos ajustados a tres muestras $T_1, T_2, T_3$:

- **Alto sesgo (rectas):** las tres rectas se parecen (varianza baja) pero ninguna sigue la parábola (sesgo alto) → **underfitting**.
- **Alta varianza (árboles sin podar):** cada árbol memoriza su muestra, difieren mucho (varianza alta), pero en promedio siguen bien a $f$ (sesgo bajo) → **overfitting**.
- **Promediar reduce la varianza:** $\bar h(x)$, el promedio de los tres árboles, sigue a $f(x)$ mejor que cualquier árbol solo. Es la intuición de bagging y Random Forest.

## El tradeoff

Al aumentar la complejidad:

- El **sesgo baja**.
- La **varianza sube**.
- El **error irreducible** no cambia.

El error de test tiene forma de U; el mínimo es el *best fit*. A la izquierda domina el sesgo (underfitting), a la derecha la varianza (overfitting).

**Qué perilla mueve la complejidad en cada modelo:**

| Modelo | Más complejo (↓ sesgo, ↑ varianza) | Más simple (↑ sesgo, ↓ varianza) |
| --- | --- | --- |
| Regresión polinomial | Grado más alto | Grado más bajo |
| Ridge / Lasso | $\alpha$ más chico | $\alpha$ más grande |
| Regresión logística (sklearn) | `C` más grande | `C` más chico |
| Árbol de decisión | Más profundidad, hojas más chicas | Menos profundidad, más datos por hoja |
| Red neuronal | Más capas y neuronas, más épocas | Menos capas, dropout, early stopping |

## Diagnóstico con la curva de aprendizaje

Riesgo en función del tamaño del train:

- El error de **train** empieza bajo (es fácil memorizar pocos datos) y sube.
- El error de **validación** empieza alto y baja.
- Ambos convergen a $B + N$: **lo que ningún dato adicional arregla**.
- La brecha entre validación y esa asíntota es la **varianza $V$**, que se achica con más datos.

| Síntoma | Diagnóstico | Qué probar |
| --- | --- | --- |
| Train y validación **altos y cercanos** | Sesgo alto | Modelo más flexible, más atributos, menos regularización |
| Train **bajo**, validación **alto** | Varianza alta | Más datos, regularizar, modelo más simple, promediar |

Más datos ayudan con la varianza pero **no** con el sesgo.

## Conexión con los otros temas

- **Regularización:** sube un poco el sesgo a cambio de bajar bastante la varianza.
- **Validación:** el gráfico train vs. validación es esta descomposición vista desde los datos; cross-validation encuentra el mínimo de la U.
- **Margen de generalización $G$:** una brecha grande entre train y validación suele indicar varianza alta.
- **Ensembles:** bagging y Random Forest promedian modelos de sesgo bajo y varianza alta (árboles profundos) para **bajar la varianza**. Boosting suma modelos de sesgo alto y varianza baja (stumps) para **bajar el sesgo**.

## Demostración

Dos "sumar y restar":

**Paso 1** (fijo $T$ y $x$, promedio en $y$):

$$
(h_T - y)^2 = (h_T - \text{reg})^2 + 2(h_T - \text{reg})(\text{reg} - y) + (\text{reg} - y)^2
$$

El término cruzado vale 0 al promediar porque $\mathbb{E}[\text{reg} - y \mid x] = 0$, y el último es $N(x)$:

$$
\mathbb{E}_y\big[(h_T - y)^2\big] = (h_T - \text{reg})^2 + N
$$

**Paso 2** (promedio en $T$):

$$
(h_T - \text{reg})^2 = (h_T - \bar h)^2 + 2(h_T - \bar h)(\bar h - \text{reg}) + (\bar h - \text{reg})^2
$$

El término cruzado vale 0 porque $\mathbb{E}_T[h_T - \bar h] = 0$; el primero es $V$ y el último $B$:

$$
\mathbb{E}_{T,y}\big[(h_T - y)^2\big] = B + V + N
$$

> 💡 **Para recordar:** sesgo = modelo demasiado rígido (falla siempre igual). Varianza = modelo demasiado sensible a la muestra. Ruido = lo que no se arregla. Bajar uno suele subir el otro; el mejor modelo minimiza la suma.
