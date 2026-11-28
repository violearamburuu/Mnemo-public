# Regularización y Árboles de decisión

A partir de los datos, la loss y el sesgo inductivo, el algoritmo obtiene la hipótesis/modelo mediante `.fit()`. El modelo entrenado ofrece una función para hacer predicciones (`.predict()`).

## Split de datos

La función de split devuelve 4 variables: `X_train`, `y_train`, `X_test`, `y_test`. Los de train se usan para entrenar; `predict(X_test)` devuelve `y_pred`, que se compara con `y_test` para medir el éxito.

En un problema de **regresión** se mide la distancia de la predicción a la etiqueta verdadera (hay que chequear que `y` sea numérico). La pérdida es la cuadrática $(\hat y-y)^2$. El sesgo inductivo puede ser, por ejemplo, polinomios de cierto grado ($b + w_1x + w_2x^2 + \dots$). ERM minimiza el **MSE**.

Con dos atributos (lluvia y temperatura) podría usar como sesgo inductivo $\hat y = b + w_1 \cdot \text{lluvia} + w_2 \cdot \text{temp}$, o algo más flexible como $\hat y = b + w_1 \cdot \text{lluvia} + w_2 \cdot \text{temp} + w_3 \cdot \text{lluvia} \cdot \text{temp} + w_4 \cdot \text{temp}^2$. El sesgo inductivo lo elijo yo; después hay que comparar las opciones con validación.

---

# Regularización

Regularizar es evitar el sobreajuste modificando la función de pérdida. Es una modificación al algoritmo que pretende reducir el error en **validación** ($V$) pero no su error empírico (en $T$).

Consiste en agregar términos de penalización a la función de costo para desalentar modelos complejos:

$$
\text{Costo}_\alpha(\theta) = \underbrace{\frac{1}{N}\sum_{i=1}^N (y_i - \hat y_i)^2}_{\text{costo original (MSE)}} + \alpha \cdot \underbrace{\Omega(w)}_{\text{penalización}}
$$

- $\alpha$ = cuánto quiero penalizar; controla la importancia del término de regularización.
- Penalización a la complejidad:
  - **Ridge (L2):** $\Omega(w) = \sum_{j=1}^D w_j^2$. Evita coeficientes grandes.
  - **Lasso (L1):** $\Omega(w) = \sum_{j=1}^D |w_j|$. Evita coeficientes grandes y además **selecciona atributos** (algunos coeficientes pueden quedar exactamente en 0; en Ridge nunca).
  - **Elastic Net:** combina las dos, $\alpha_1\sum|w_j| + \alpha_2\sum w_j^2$.

**¿Por qué penalizar coeficientes grandes?** Un modelo sobreajustado suele tener coeficientes enormes que se compensan entre sí para pasar exactamente por cada punto. Al obligar a que los $w_j$ sean chicos, la curva se vuelve más suave y generaliza mejor: un poco más de sesgo a cambio de bastante menos varianza.

**¿Por qué Lasso puede dar ceros y Ridge no?** La derivada de $w_j^2$ es $2w_j$: cerca de 0 la penalización casi deja de empujar, así que el coeficiente queda chico pero no llega a 0. La derivada de $|w_j|$ es siempre $\pm 1$: empuja con la misma fuerza y termina llevándolo a 0. Geométricamente, la región $\sum|w_j| \le t$ es un rombo con puntas sobre los ejes y el óptimo suele caer en una punta.

> ⚠️ **Detalles importantes:**
> - El bias $b$ **no** se penaliza (solo desplaza la recta, no la hace más compleja).
> - Hay que **estandarizar** los atributos antes de regularizar; si no, la penalización trata injustamente a atributos en escalas distintas.
> - $\alpha = 0$ es la regresión lineal común. $\alpha \to \infty$ deja todos los $w_j$ en 0 y el modelo predice siempre el promedio.

## Elegir $\alpha$

**Ridge/Lasso:** a medida que $\alpha$ aumenta, el error de train sube y el de validación baja al principio. En un punto $\alpha$ es tan grande que todos los coeficientes se hacen 0, quedando solo $b$ (el promedio), y ambos errores suben. Se busca $\alpha$ en el **mínimo del error de validación** (la curva tiene forma de U).

- Eje X: $\alpha$. Hacia la derecha se penaliza más → modelo más simple. A la derecha del mínimo hay **underfitting**, a la izquierda **overfitting**.

**Regresión polinomial:** el eje X es el grado del polinomio. Hacia la derecha el modelo es más complejo. A la derecha del mínimo hay sobreajuste y a la izquierda subajuste: es el caso invertido respecto a Ridge/Lasso.

> Para el obligatorio es cuestión de ir probando qué $\alpha$ da menor error de validación.

```py
from sklearn.linear_model import RidgeCV, LassoCV
from sklearn.pipeline import make_pipeline
from sklearn.preprocessing import StandardScaler

alphas = [0.001, 0.01, 0.1, 1, 10, 100]
ridge = make_pipeline(StandardScaler(), RidgeCV(alphas=alphas))
lasso = make_pipeline(StandardScaler(), LassoCV(alphas=alphas, cv=5))
ridge.fit(X_train, y_train)
lasso.fit(X_train, y_train)
print(lasso[-1].alpha_, lasso[-1].coef_)   # chosen alpha and coefficients (some may be 0)
```

---

# Árboles de decisión

**Recursive binary splitting:** ir separando los datos mediante preguntas de sí o no.

Un árbol sirve para clasificación y para regresión. Sus partes:

- **Nodo raíz:** el primero, contiene todos los datos.
- **Nodos internos:** cada uno hace una pregunta sobre un atributo, por ejemplo ¿Outlook = Overcast? o, si es numérico, ¿Temperatura ≤ 21?
- **Hojas:** nodos finales; cada una da una predicción (clase mayoritaria, o promedio en regresión).

Para predecir un dato nuevo, se lo baja desde la raíz respondiendo las preguntas hasta llegar a una hoja.

**El algoritmo (greedy, de arriba hacia abajo):**

1. Empezar con todos los datos en la raíz.
2. Probar todas las preguntas posibles (cada atributo y cada valor o umbral) y quedarse con la que **más reduce el error** (o la impureza) de los hijos.
3. Dividir los datos según esa pregunta.
4. Repetir recursivamente en cada hijo hasta un criterio de parada: nodo puro, profundidad máxima o muy pocos datos.

Es **glotón** porque en cada paso elige la mejor pregunta en ese momento, sin mirar si otra dejaría un árbol mejor más adelante.

## Ejemplo (dataset Play Tennis, 14 días)

Sin usar los atributos, la mejor predicción es el **voto mayoritario**. Si el 70 % de los días se jugó, la mejor predicción es "se juega". Cuanto mayor el desbalance entre clases, menor el error.

Pregunta en la raíz: **¿Outlook = Overcast?**

- Izquierda (sí): N = 4, Yes = 4, No = 0 → predicción Yes.
- Derecha (no): N = 10, Yes = 5, No = 5 → predicción No (las clases están balanceadas; el error es el mismo con cualquier predicción).

Probabilidad de error: $\frac{4}{14}\times \frac{0}{4} + \frac{10}{14} \times \frac{5}{10} \approx 0.36$

En el nodo derecho se pregunta **¿Humidity = Normal?**, quedando dos hojas de 5 datos con 1 error cada una. Probabilidad de error en $T$:

$\frac{4}{14}\times 0 + \frac{5}{14}\times \frac{1}{5} + \frac{5}{14} \times \frac{1}{5} \approx 0.14$

La probabilidad de error de un árbol es la suma, para cada hoja, de:

$$
\frac{\text{elementos en la hoja}}{\text{elementos en la raíz}}\times \frac{\text{elementos de la hoja que no coinciden con la predicción}}{\text{elementos en la hoja}}
$$

(peso × error local)

## Árboles de regresión

Se hace lo mismo, pero en cada hoja la predicción es el **promedio de los targets**. Si en la hoja Humidity = Normal hay targets 100, 200 y 300, la predicción es 200.

La pregunta que se elige es la que minimiza el **MSE ponderado** de los hijos:

$$
\frac{|H_{True}|}{|H|}\text{MSE}(H_{True}) + \frac{|H_{False}|}{|H|}\text{MSE}(H_{False})
$$

El resultado es una función **escalonada**: constante dentro de cada hoja.

## Hiperparámetros y sobreajuste

Si se deja crecer sin límite, el árbol termina con una hoja por dato y error 0 en entrenamiento: memoriza. La profundidad cumple el mismo papel que $\alpha$ o el grado del polinomio.

| Hiperparámetro (sklearn) | Qué controla |
| --- | --- |
| `max_depth` | Profundidad máxima |
| `min_samples_split` | Mínimo de datos para dividir un nodo |
| `min_samples_leaf` | Mínimo de datos en cada hoja |
| `criterion` | `gini` o `entropy` (clasificación), `squared_error` (regresión) |
| `ccp_alpha` | Poda: penaliza la cantidad de hojas, como una regularización |

## Ventajas y desventajas

| Ventajas | Desventajas |
| --- | --- |
| Fáciles de interpretar y dibujar | Alta varianza: un cambio chico en los datos cambia mucho el árbol |
| No necesitan escalar atributos | Tienden a sobreajustar si no se limitan |
| Capturan relaciones no lineales e interacciones | Fronteras siempre paralelas a los ejes ("escalones") |

La alta varianza se ataca después con **ensembles** (ver `07-ensembles.md`).

```py
from sklearn.tree import DecisionTreeClassifier, DecisionTreeRegressor, plot_tree

tree = DecisionTreeClassifier(max_depth=3, criterion="gini")
tree.fit(X_train, y_train)
plot_tree(tree, feature_names=X_train.columns, filled=True)
```
