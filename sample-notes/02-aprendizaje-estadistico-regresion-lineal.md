# Aprendizaje Estadístico y Regresión Lineal

# Parte 1 — Aprendizaje estadístico

## 1. Atributos y etiquetas

**El problema de fondo:** clasificación binaria — a cada objeto le corresponde una de dos clases posibles.

- $\mathcal{Y} = \{\text{Cat}, \text{Dog}\}$: el **espacio de etiquetas**, el conjunto de respuestas posibles que puede dar el modelo.
- $\mathcal{X} \subset \mathbb{R}^D$: el **espacio de atributos** (features).

**¿Por qué representamos todo como vectores en $\mathbb{R}^D$?** Una computadora no puede "ver" un gato: necesita números. Entonces convertimos cada instancia (imagen de un animal) en un vector de $D$ números que capturan características relevantes (tamaño de nariz, forma de oreja, etc.). Esta transformación "objeto del mundo real" → "vector de números" es un paso crítico del pipeline: si los atributos elegidos no son informativos, ningún algoritmo va a poder separar bien las clases, por más sofisticado que sea.

En el ejemplo, $D=2$ (nose size, ear shape) para poder graficar en 2D, pero en la práctica $D$ puede ser enorme (miles o millones de atributos, como los píxeles de una imagen).

## 2. Datos

$T = \{(x_i, y_i)\}_{i=1}^N$: la **muestra** que tenemos disponible para aprender.

| Símbolo | Qué es |
| --- | --- |
| $T$ | El conjunto de datos completo — la muestra para entrenar. |
| $(x_i, y_i)$ | Un par individual: el vector de atributos $x_i$ de la instancia $i$ y su etiqueta $y_i$. |
| $i$ | El índice que recorre las instancias. |
| $N$ | La cantidad total de instancias (en el ejemplo de las slides, $N=12$). |

$\mathbf{X} \in \mathbb{R}^{(N,D)}$ (matriz de diseño) y $\mathbf{y} \in \mathcal{Y}^N$ (vector de etiquetas) son la forma **tabular** de organizar $T$: cada fila de $\mathbf{X}$ es un $x_i$, y la fila $i$ de $\mathbf{y}$ es su etiqueta $y_i$.

| Símbolo | Qué es |
| --- | --- |
| $\mathbf{X}$ | La matriz de diseño: todos los $x_i$ juntos. |
| $N$ | Cantidad de filas de $\mathbf{X}$ = cantidad de instancias. |
| $D$ | Cantidad de columnas = cantidad de atributos por instancia. |
| $\mathbb{R}^{(N,D)}$ | Matrices de números reales con $N$ filas y $D$ columnas. |
| $\mathbf{y}$ | El vector de etiquetas, una por instancia. |
| $\mathcal{Y}^N$ | Todos los vectores de $N$ etiquetas posibles. |

**¿Por qué importa?** Es literalmente lo que le das de entrada a cualquier algoritmo de ML: una matriz de números y un vector de etiquetas.

## 3. Distribución (desconocida)

**La suposición central:** existe una distribución de probabilidad $\mathcal{D}$ sobre $\mathcal{X} \times \mathcal{Y}$ que gobierna cómo se generan los pares $(x,y)$, y **nunca la conocemos**. Solo tenemos una muestra finita $T$ extraída de $\mathcal{D}$ de forma **i.i.d.** (independientes e idénticamente distribuidas).

**¿Por qué probabilidad y no una función determinística $y = f(x)$?** Dos animales distintos pueden tener exactamente los mismos atributos y distinta clase (variabilidad, ruido de medición, atributos insuficientes). No existe una $f$ perfecta; existe una tendencia probabilística.

De $\mathcal{D}$ se derivan:

- **Marginal $p(x)$:** qué tan probable es observar este vector de atributos, sin importar la etiqueta.
- **Marginal $p(y)$:** qué tan frecuente es cada clase en general (en el ejemplo, 50 %/50 %).
- **Condicional $p(y \mid x)$:** dado este $x$, la probabilidad de cada etiqueta. **Es lo que queremos conocer para clasificar.** Ej: con $x=v_1$, 75 % gato y 25 % perro.

El objetivo del aprendizaje es aproximar bien $p(y\mid x)$ (o la decisión que se deriva de ella).

## 4. Hipótesis o modelo

**Aprender = usar $T$ para construir una función $h: \mathcal{X} \to \mathcal{Y}$** que aproxime la regla de decisión ideal basada en $p(y\mid x)$.

La regla ideal (bayesiana):

$$
h(x) = \begin{cases} \text{Cat} & \text{si } p(\text{Cat}\mid x) \ge 1/2 \\ \text{Dog} & \text{si } p(\text{Cat}\mid x) < 1/2 \end{cases}
$$

No conocemos $p(y\mid x)$, así que usamos $T$ para construir una $h$ que se le acerque. Geométricamente, $h$ define una **frontera de decisión**. Toda $h$ sale de un conjunto de funciones candidatas $\mathcal{H}$ (el espacio de hipótesis).

## 5. Sesgo inductivo

Si $\mathcal{H}$ fuera el conjunto de *todas* las funciones posibles, el algoritmo podría memorizar cada punto de $T$: error cero en entrenamiento, pero ninguna generalización. Sin restringir $\mathcal{H}$, aprender de una muestra finita es imposible.

**Por eso $\mathcal{H}$ se llama sesgo inductivo:** es la suposición que el algoritmo trae *antes* de ver los datos sobre qué fronteras son razonables.

- $\mathcal{H} = $ **Rectas**: sesgo fuerte (muy restrictivo). Si la separación real no es lineal, nunca la va a representar bien.
- $\mathcal{H} = $ **Poligonales**: sesgo más débil (más flexible). Se ajusta mejor a formas complejas, pero es más propenso a sobreajustar.

**Trade-off central:** $\mathcal{H}$ más flexible → mejor ajuste de entrenamiento pero más riesgo de sobreajuste; $\mathcal{H}$ más restringido → menos sobreajuste pero riesgo de subajuste.

Dentro de cualquier $\mathcal{H}$, la hipótesis suele tener la misma forma que la regla ideal, pero con una **estimación** de $p(\text{Cat}\mid x)$ construida a partir de $T$.

## 6. Predicción y error de generalización

La pregunta que importa no es "¿qué tan bien funciona $h$ en $T$?" sino **"¿qué tan bien funciona en datos nuevos?"**: el **error de generalización**. Que a $h$ le vaya bien en $T$ no garantiza nada sobre puntos nuevos. Un buen modelo debería fallar parecido en $T$ y en datos nuevos; si falla mucho más en datos nuevos, es sobreajuste. Por eso se evalúa en un conjunto separado de **validación**.

## 7. Función de pérdida (loss) y costo

**Pérdida de una predicción individual:** $\text{Loss}(\hat{y}, y) = L(\hat{y}, y)$ compara la predicción $\hat{y} = h(x)$ con la verdad $y$ para **una instancia**.

**Pérdida 0-1:**

$$
L(\hat{y}, y) = \mathbb{1}_{\{\hat{y} \neq y\}} = \begin{cases} 1 & \text{si } \hat{y} \neq y \\ 0 & \text{si } \hat{y} = y \end{cases}
$$

**Costo (riesgo, error) empírico** de $h$ sobre todo $T$:

$$
\text{Costo}_T(h) = \mathbb{E}_{(x,y)\in T}\big[\text{Loss}(h(x), y)\big] = \frac{1}{|T|}\sum_{(x,y)\in T} \text{Loss}(h(x), y)
$$

Como $T$ es finito y cada elemento pesa lo mismo, la esperanza sobre $T$ es simplemente el **promedio** de las pérdidas.

**¿Por qué "empírico"?** Porque se calcula sobre la muestra $T$, no sobre $\mathcal{D}$ (eso sería el riesgo verdadero, que no podemos calcular). Con pérdida 0-1, $\text{Costo}_T(h)$ es exactamente el **porcentaje de error** sobre $T$.

## 8. Minimización del costo empírico (ERM)

**ERM (Empirical Risk Minimization):**

$$
h_T = \arg\min_{h \in \mathcal{H}} \text{Costo}_T(h)
$$

De todas las funciones que $\mathcal{H}$ permite, elegir la que comete menos errores en $T$. En la práctica se usan pérdidas diferenciables y métodos numéricos (descenso por gradiente).

**El peligro:** con $\mathcal{H}$ muy flexible, ERM puede memorizar el ruido de $T$ (**sobreajuste**).

**La solución práctica:** un conjunto de validación $V$, de la misma $\mathcal{D}$ pero **independiente** de $T$:

$$
\text{Costo}_V(h_T) = \frac{1}{|V|}\sum_{(x,y)\in V} \text{Loss}(h_T(x), y)
$$

Se busca $\text{Costo}_V(h_T) \approx \text{Costo}_T(h_T)$. Si $\text{Costo}_V$ es mucho mayor, hay sobreajuste.

## 9. En resumen — el algoritmo de ML

**Insumos** (Datos + Loss + Sesgo inductivo) → **ERM** (`.fit`) → **Modelo** = Parámetros + Procedimiento de predicción (`.predict`)

## Cómo se conecta todo

1. Existe una realidad probabilística desconocida $\mathcal{D}$ (vía $p(y\mid x)$); solo tenemos una muestra $T$.
2. Aprender es construir $h: \mathcal{X}\to\mathcal{Y}$ que aproxime la regla ideal.
3. $h$ sale de $\mathcal{H}$ (sesgo inductivo); elegirlo es un trade-off flexibilidad vs. sobreajuste.
4. Lo que importa es el error en datos **nuevos**.
5. Se mide el error con la pérdida $L(\hat y, y)$ y el costo empírico $\text{Costo}_T(h)$.
6. ERM elige $h_T = \arg\min_{h\in\mathcal{H}} \text{Costo}_T(h)$.
7. Se chequea la generalización con $\text{Costo}_V(h_T)$.
8. **Datos + Loss + Sesgo inductivo → (ERM/.fit) → Modelo (parámetros + .predict)**.

---

# Parte 2 — Regresión lineal

Teniendo los datos $(x_i,y_i)$, querés una función que prediga $y$ a partir de $x$. La regresión lineal asume que esa relación es (aproximadamente) una recta.

Si $y_i = f(x_i) + \epsilon_i$ (función verdadera más ruido de media 0), la mejor predicción posible —la que minimiza el error cuadrático esperado— es $f(x) = \mathbb{E}[y \mid x]$. Como no la conocemos, la aproximamos con una recta.

## Modelo univariado

$$
\hat y = b + wx
$$

- $b$ = ordenada en el origen
- $w$ = pendiente

Para elegir la mejor recta se minimiza el costo empírico, que es el **MSE** (error cuadrático medio):

$$
\text{Costo}(\theta)=\frac{1}{N}\sum^N_{i=1}(y_i-b-wx_i)^2, \qquad \theta = [b, w]
$$

**1. Fijar $w$ y optimizar $b$.** El número $a$ que minimiza $\sum (A_i - a)^2$ es el promedio $\bar{A}$. Tomando $A_i = y_i - wx_i$:

$$
b = \bar y - w\bar x
$$

**2. Sustituir y optimizar $w$.** Reemplazando $b$:

$y_i - b - wx_i = (y_i-\bar y) - w(x_i-\bar x)$

Elevando al cuadrado y distribuyendo la sumatoria:

$$
J(w)=\frac{1}{N}\sum_i(y_i-\bar y)^2 - 2w\frac{1}{N}\sum_i(x_i-\bar x)(y_i-\bar y) + w^2\frac{1}{N}\sum_i(x_i-\bar x)^2
$$

$$
J(w)=var(y) - 2w\cdot cov(x,y) + w^2\cdot var(x)
$$

Varianza y covarianza:

$$
var(x)=\frac{1}{N}\sum^N_{i=1}(x_i-\bar x)^2 \qquad cov(x,y)=\frac{1}{N}\sum^N_{i=1}(x_i-\bar x)(y_i - \bar y)
$$

- $cov > 0$: cuando $x$ crece, $y$ tiende a crecer (lluvia y cosecha).
- $cov < 0$: cuando $x$ crece, $y$ tiende a bajar (precio y cantidad comprada).
- $cov \approx 0$: no hay relación lineal clara.

Como $J(w)$ es una parábola con coeficiente positivo en $w^2$, tiene un único mínimo. Derivando e igualando a 0:

$$
\hat w = \frac{cov(x,y)}{var(x)}
$$

Reemplazando:

$$
J(\hat w)=var(y)\left(1-\frac{cov(x,y)^2}{var(x)\,var(y)}\right) = var(y)(1-r^2)
$$

Es el menor MSE que una recta puede lograr sobre esos datos.

**$r^2$ (coeficiente de determinación):** qué proporción de la variación de $y$ explica el modelo, entre 0 y 1.

- $r^2=1$: la recta pasa exactamente por todos los puntos.
- $r^2=0$: igual que predecir siempre el promedio de $y$.
- $r^2=0.90$: explica el 90 % de la variación; el 10 % restante es ruido o lo que $x$ no puede predecir.

## Modelo multivariado

Con $D$ atributos:

$$
\hat y = b + w_1x^{(1)} + w_2x^{(2)} + \dots, \qquad \theta = [b, w_1, w_2, \dots]
$$

**Forma matricial.** Agregando a $\mathbf{X}$ una primera columna de unos (para que $b$ sea un coeficiente más):

$$
\hat{\mathbf{y}} = \mathbf{X}\theta, \qquad \text{Costo}(\theta) = \frac{1}{N}\lVert \mathbf{y} - \mathbf{X}\theta \rVert^2
$$

Derivando e igualando a 0 se obtienen las **ecuaciones normales**:

$$
\hat\theta = (\mathbf{X}^T\mathbf{X})^{-1}\mathbf{X}^T\mathbf{y}
$$

Es la generalización de $\hat w = cov(x,y)/var(x)$. Para que exista la inversa, los atributos no pueden ser combinación lineal unos de otros; si dos columnas están muy correlacionadas la solución es inestable (**multicolinealidad**) y ayuda la regularización. Con $D$ o $N$ muy grandes se usa **descenso por gradiente** en vez de invertir la matriz.

**Interpretación de los coeficientes:** $w_j$ es cuánto cambia $\hat y$ cuando $x^{(j)}$ aumenta una unidad, **manteniendo los demás atributos fijos**. Para comparar tamaños de coeficientes, los atributos tienen que estar estandarizados.

## Regresión polinomial

La regresión lineal es lineal en los **parámetros**, no necesariamente en $x$. Agregando como atributos $x^2, x^3, \dots$:

$$
\hat y = b + w_1x + w_2x^2 + \dots + w_px^p
$$

El grado $p$ es un **hiperparámetro** (define el sesgo inductivo) y se elige con validación.

## Métricas de regresión

| Métrica | Fórmula | Lectura |
| --- | --- | --- |
| MSE | $\frac{1}{N}\sum(y_i-\hat y_i)^2$ | Penaliza mucho los errores grandes; unidades al cuadrado |
| RMSE | $\sqrt{\text{MSE}}$ | Mismas unidades que $y$ |
| MAE | $\frac{1}{N}\sum\lvert y_i-\hat y_i\rvert$ | Menos sensible a outliers |
| $R^2$ | $1 - \frac{\text{MSE}}{var(y)}$ | Proporción de variación explicada (1 perfecto, 0 = predecir el promedio) |

## Overfitting y underfitting

**Overfitting:** la curva se vuelve tan retorcida que el modelo memoriza los datos y no generaliza. Se detecta porque el error de entrenamiento es bajo y el de validación es alto. Con polinomios: mientras más grado, más exactitud en los puntos pero más torsión entre ellos.

**Underfitting:** modelo demasiado simple (una recta para datos con forma de parábola); error alto en entrenamiento y en validación.

Formas de combatir el overfitting:

- Bajar la complejidad (menor grado).
- Conseguir más datos.
- **Regularizar** (Ridge / Lasso, ver `03-regularizacion-arboles.md`).
- Elegir la complejidad con validación o cross-validation.

## Código en sklearn

```py
from sklearn.linear_model import LinearRegression
from sklearn.preprocessing import PolynomialFeatures
from sklearn.pipeline import make_pipeline
from sklearn.metrics import mean_squared_error, r2_score

model = LinearRegression()
model.fit(X_train, y_train)
print(model.intercept_, model.coef_)   # b and w

y_pred = model.predict(X_test)
print(mean_squared_error(y_test, y_pred), r2_score(y_test, y_pred))

# polynomial regression of degree 3
poly_model = make_pipeline(PolynomialFeatures(degree=3), LinearRegression())
poly_model.fit(X_train, y_train)
```
