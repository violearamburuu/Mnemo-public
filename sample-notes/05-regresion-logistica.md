# Regresión Logística → Clasificación

## El problema

Es un algoritmo de **clasificación** (a pesar del nombre). Atributos $x \in \mathbb{R}^D$ y etiqueta binaria $y \in \{0, 1\}$. En vez de predecir un valor, se estima la **probabilidad** $P(y = 1 \mid x)$.

**¿Por qué no regresión lineal?** Una recta $w \cdot x + b$ puede dar valores menores que 0 o mayores que 1, que no son probabilidades. Además, con loss cuadrática, un punto muy alejado del borde arrastra la recta aunque esté bien clasificado.

## El modelo

Combinación lineal pasada por la **sigmoide**:

$$
z = w \cdot x + b, \qquad h(x) = \sigma(z) = \frac{1}{1 + e^{-z}}
$$

La sigmoide lleva cualquier real al intervalo $(0, 1)$:

- $z \to +\infty \Rightarrow \sigma(z) \to 1$
- $z = 0 \Rightarrow \sigma(z) = 0.5$
- $z \to -\infty \Rightarrow \sigma(z) \to 0$

Su derivada: $\sigma'(z) = \sigma(z)\,(1 - \sigma(z))$.

Se interpreta $h(x) = P(y = 1 \mid x)$ y se clasifica con un umbral (por defecto 0.5):

$$
\hat y = \begin{cases} 1 & \text{si } h(x) \ge 0.5 \iff w \cdot x + b \ge 0 \\ 0 & \text{en otro caso} \end{cases}
$$

**Ejemplo numérico:** un atributo (horas de estudio), $w = 1.5$, $b = -4$. Con $x = 3$: $z = 0.5$, $h(x) = \sigma(0.5) \approx 0.62$ → 62 % de probabilidad de aprobar, predice $\hat y = 1$. La frontera está en $1.5x - 4 = 0$, o sea $x \approx 2.67$ horas.

## Frontera de decisión

La frontera es $w \cdot x + b = 0$: un **hiperplano**. La regresión logística es un **clasificador lineal**; su sesgo inductivo $\mathcal{H}$ son los separadores lineales. No captura fronteras curvas salvo que se agreguen atributos no lineales ($x_1^2$, $x_1 x_2$), como en la regresión polinomial.

## Interpretación: odds y log-odds

Si $p = P(y=1 \mid x)$, los **odds** son $\frac{p}{1-p}$. Despejando:

$$
\log \frac{p}{1-p} = w \cdot x + b
$$

El **logit** es lineal en $x$: aumentar $x_j$ en una unidad suma $w_j$ a los log-odds, o sea **multiplica los odds por $e^{w_j}$**. Ejemplo: $w_j = 0.7 \Rightarrow e^{0.7} \approx 2$, cada unidad extra de $x_j$ duplica los odds de la clase 1 (con el resto fijo).

## La función de costo: log-loss

Se maximiza la **verosimilitud**. La probabilidad que el modelo asigna a la etiqueta correcta es:

$$
P(y_i \mid x_i) = h(x_i)^{y_i} \left(1 - h(x_i)\right)^{1 - y_i}
$$

Maximizar el producto equivale a minimizar el negativo del log promedio:

$$
\text{Costo}(w, b) = -\frac{1}{N} \sum_{i=1}^{N} \Big[ y_i \log h(x_i) + (1 - y_i) \log\big(1 - h(x_i)\big) \Big]
$$

Es la **entropía cruzada binaria** (log-loss): la loss de ERM para este algoritmo, como Gini en árboles o MSE en regresión lineal.

- $y = 1$ y $h \approx 1$: costo $\approx 0$.
- $y = 1$ y $h \approx 0$: costo $\to \infty$.
- $y = 0$: al revés, el costo es $-\log(1 - h)$.

Ejemplo: $y = 1$, $h = 0.9$ → $-\log 0.9 \approx 0.11$; $h = 0.1$ → $-\log 0.1 \approx 2.3$. Castiga fuertemente estar **seguro y equivocado**.

**¿Por qué no MSE?** Con la sigmoide adentro, el MSE deja de ser convexo y su gradiente se multiplica por $\sigma'(z)$, casi 0 cuando el modelo está muy seguro y equivocado. La log-loss evita las dos cosas.

## Cómo se entrena

**No hay fórmula cerrada**, pero el costo es **convexo**, así que el descenso por gradiente converge al mínimo global:

$$
\frac{\partial \text{Costo}}{\partial w} = \frac{1}{N} \sum_{i=1}^{N} \big(h(x_i) - y_i\big)\, x_i
$$

Igual que en regresión lineal, pero con $h$ sigmoide. Cada paso: $w \leftarrow w - \eta \cdot \nabla_w \text{Costo}$.

## Regularización

$$
\text{Costo}_\alpha(w) = \text{Costo}(w) + \alpha \sum_j w_j^2 \;(\text{L2}) \quad \text{o} \quad + \alpha \sum_j |w_j| \;(\text{L1})
$$

Especialmente importante: si los datos son **linealmente separables**, el costo baja indefinidamente aumentando $|w|$ y los pesos divergen. La regularización lo evita y baja la varianza.

**Ojo con sklearn:** `LogisticRegression` usa `C`, el **inverso** de la fuerza: $C \approx 1/\alpha$. `C` chico = más regularización. Por defecto aplica L2.

## Más de dos clases

**Softmax (multinomial):** un vector de pesos $w_k$ por clase:

$$
P(y = k \mid x) = \frac{e^{w_k \cdot x + b_k}}{\sum_{j} e^{w_j \cdot x + b_j}}
$$

Con $K = 2$ se reduce a la sigmoide. La loss es la entropía cruzada categórica.

**One-vs-Rest (OvR):** $K$ regresiones logísticas binarias ("clase $k$" vs. "el resto"); se predice la clase con mayor probabilidad.

## Métricas de clasificación

**Matriz de confusión:**

|  | Predice 1 | Predice 0 |
| --- | --- | --- |
| **Real 1** | TP (verdadero positivo) | FN (falso negativo) |
| **Real 0** | FP (falso positivo) | TN (verdadero negativo) |

| Métrica | Fórmula | Responde a |
| --- | --- | --- |
| Accuracy | $\frac{TP + TN}{TP + TN + FP + FN}$ | ¿Qué proporción acerté en total? |
| Precision | $\frac{TP}{TP + FP}$ | De los que predije positivos, ¿cuántos lo eran? |
| Recall | $\frac{TP}{TP + FN}$ | De los positivos reales, ¿cuántos encontré? |
| F1 | $2 \cdot \frac{\text{precision} \cdot \text{recall}}{\text{precision} + \text{recall}}$ | Balance entre precision y recall |

> ⚠️ **Accuracy engaña con clases desbalanceadas.** Si el 95 % de los mails no es spam, un modelo que siempre dice "no spam" tiene 95 % de accuracy y recall 0. Mirar precision, recall, F1 o AUC.

**Precision vs recall:** subir el umbral → más precision, menos recall; bajarlo → lo contrario. En un test médico importa el recall; en un filtro de spam, la precision.

**ROC y AUC:** la curva ROC grafica recall contra la tasa de falsos positivos $\frac{FP}{FP + TN}$ para todos los umbrales. **AUC** = área bajo la curva: 1 perfecto, 0.5 como tirar una moneda. No depende del umbral.

## En sklearn

```py
from sklearn.linear_model import LogisticRegressionCV
from sklearn.pipeline import make_pipeline
from sklearn.preprocessing import StandardScaler
from sklearn.metrics import confusion_matrix, classification_report, roc_auc_score

model = make_pipeline(
    StandardScaler(),                      # standardize: the penalty depends on scale
    LogisticRegressionCV(Cs=10, cv=5)      # choose C with 5-fold cross-validation
)
model.fit(X_train, y_train)

probs = model.predict_proba(X_test)[:, 1]  # P(y = 1 | x)
preds = model.predict(X_test)              # threshold at 0.5

print(confusion_matrix(y_test, preds))
print(classification_report(y_test, preds))   # precision, recall, f1 per class
print(roc_auc_score(y_test, probs))
```

## Conexión con los temas anteriores

- **Sesgo-varianza:** sesgo relativamente alto (solo fronteras lineales) y varianza baja. Con muchos atributos o pocos datos puede sobreajustar → regularizar.
- **Validación:** `C` (o $\alpha$) se elige con cross-validation; el error final se reporta en un test intacto. Para evaluar: accuracy, precision/recall o AUC; log-loss es el criterio de entrenamiento.
- **Umbral:** 0.5 no es sagrado. Si un falso negativo cuesta mucho más que un falso positivo, se baja el umbral.

## Resumen

| Concepto | Regresión logística |
| --- | --- |
| Tipo | Clasificación (probabilística) |
| Modelo | $h(x) = \sigma(w \cdot x + b)$ |
| Frontera | Lineal (hiperplano) |
| Loss | Entropía cruzada (log-loss) |
| Optimización | Gradiente (costo convexo) |
| Regularización | L2 por defecto; L1 para selección de atributos |
| Interpretación | $e^{w_j}$ = factor multiplicativo sobre los odds |
