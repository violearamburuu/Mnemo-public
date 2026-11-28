# Árboles (parte 2), Validación y Selección de modelos

| Algoritmo | Problema de ML | Sesgo inductivo | Función de pérdida |
| --- | --- | --- | --- |
| Regresión lineal | Regresión | $b + w_1x_1 + \dots$ | $(\hat y - y)^2$ |
| Árboles de clasificación | Clasificación | Árboles de altura $n$ | Gini o entropía |
| Árboles de regresión | Regresión | Árboles de altura $n$ | Cuadrática |

Gini y entropía miden la **impureza** de un nodo (qué tan mezcladas están las clases):

- **Gini:** el nombre viene del coeficiente de Gini de economía (desigualdad), pero en árboles es la probabilidad de que dos ejemplos elegidos al azar del nodo sean de clases distintas.
- **Entropía:** de la teoría de la información; mide el desorden del nodo. Vale 0 si es puro y es máxima con clases repartidas en partes iguales.

En la práctica dan árboles muy parecidos. Gini es el default de sklearn porque es más barato (no tiene logaritmos).

## Gini

Una hoja es **pura** cuando todos sus ejemplos son de la misma clase, e **impura** cuando hay mezcla (más impura cuanto más parejo el reparto).

El árbol, en cada split, busca **reducir la impureza** de los hijos respecto al padre. Pero:

- **Hojas muy puras** → árbol grande que memoriza → **overfitting**.
- **Hojas algo impuras** → árbol más simple que generaliza mejor, con menos precisión por nodo.

$$
\text{Gini} = \text{Prob}[y_1 \neq y_2] = 1-\sum^m_{c=1}p_c^2
$$

- $p_c$ = proporción del nodo que es de la clase $c$.
- Se suman los cuadrados de las proporciones y se le restan a 1.

Valores de referencia (dos clases): puro → 0; 50/50 → $1 - 0.5^2 - 0.5^2 = 0.5$ (máximo). Con $m$ clases el máximo es $1 - 1/m$.

> 💡 El Gini **ponderado** de los hijos nunca es mayor que el del padre: dividir nunca empeora la impureza en entrenamiento. Por eso, si el único criterio fuera bajar el Gini, el árbol nunca pararía de crecer.

## Entropía

$$
H = -\sum^m_{c=1} p_c \log_2 p_c
$$

(con $0 \cdot \log 0 = 0$). Dos clases: puro → 0; 50/50 → 1 (máximo).

La mejor pregunta es la de mayor **ganancia de información**:

$$
\text{Ganancia}(P) = H(\text{padre}) - \left(\frac{|H_{True}|}{|H|} H(H_{True}) + \frac{|H_{False}|}{|H|} H(H_{False})\right)
$$

## Ejemplo

| Student | GPA | Studied | Passed |
| --- | --- | --- | --- |
| 1 | L | F | F |
| 2 | L | T | T |
| 3 | M | F | F |
| 4 | M | T | T |
| 5 | H | F | T |
| 6 | H | T | T |
| 7 | H | F | F |

**Raíz:** N = 7, T = 4, F = 3. Gini $= 1 - (3/7)^2 - (4/7)^2 = 24/49 \approx 0.49$.

## Elegir la mejor pregunta: Gini ponderado

Una pregunta genera hijos con Ginis distintos y **tamaños distintos**; se pesa cada Gini por la fracción de datos del padre que tiene ese hijo. Para $P: ¿A=v?$:

$$
G(P;H)=\frac{|H_{True}|}{|H|}\cdot G(y;H_{True})+\frac{|H_{False}|}{|H|}\cdot G(y;H_{False})
$$

- $|H|$ = ejemplos en el padre
- $|H_{True}|, |H_{False}|$ = ejemplos en cada hijo
- $G(y;H_{True}), G(y;H_{False})$ = Gini de cada hijo

**Split "¿Studied?":**

- Sí: N=3 (T=3, F=0) → Gini 0 → predice T
- No: N=4 (T=1, F=3) → Gini $1 - 0.5625 - 0.0625 = 0.375$ → predice F
- Ponderado: $\frac{3}{7}\cdot 0 + \frac{4}{7}\cdot 0.375 \approx$ **0.214**

**Split "¿GPA = H?":**

- Sí: N=3 (T=2, F=1) → Gini $\approx 0.444$
- No: N=4 (T=2, F=2) → Gini $0.5$
- Ponderado: $\frac{3}{7}\cdot 0.444 + \frac{4}{7}\cdot 0.5 \approx$ **0.476**

El árbol elige **"¿Studied?"** (0.214 < 0.476).

## ¿Cuándo dejar de preguntar?

Si el único criterio fuera minimizar el Gini de entrenamiento, el árbol seguiría hasta que todas las hojas sean puras, se acaben las variables o los ejemplos: memorizaría. Una hoja con un solo ejemplo tiene Gini 0 automáticamente, y eso no es aprender un patrón.

**Gini de train ≠ error real.** Hay que medir el error en un **set de validación** a medida que el árbol crece:

- **Error de entrenamiento:** baja monótonamente, casi siempre hacia 0.
- **Error de validación:** baja al principio, llega a un mínimo y después **sube** (empieza a memorizar ruido).

> El punto óptimo para frenar es el mínimo del error de validación, **no** donde el Gini de train llega a 0.

---

# Validación y selección de modelos

## El problema de fondo

ERM minimiza el error en entrenamiento, pero importa el error en datos **nuevos**. Medir sobre los datos de entrenamiento da una estimación demasiado optimista.

- **Costo empírico** $\text{Costo}_T(h)$: error en el conjunto de entrenamiento.
- **Costo en validación** $\text{Costo}_V(h_T)$: error en una muestra $V$ independiente de $T$.

**Margen de generalización:**

$$
G(h) = \text{Costo}_V(h) - \text{Costo}_T(h)
$$

Si $G$ es grande, el modelo no generaliza. Una causa típica es el **sobreajuste**: $h$ sobreajusta $T$ si existe $h'$ tal que

$$
\text{Costo}_T(h') > \text{Costo}_T(h) \text{ pero } \text{Costo}_V(h') < \text{Costo}_V(h)
$$

En ese caso $G(h') < G(h)$.

**Parámetros vs hiperparámetros:** los **parámetros** los aprende `.fit` (los $w$, las preguntas de un árbol). Los **hiperparámetros** los elige uno antes ($\alpha$, profundidad máxima, grado). Cada combinación define un sesgo inductivo distinto; elegirlos es la **selección de modelos**.

## Holdout

Partir los datos al azar en dos:

- **Train** (70-90 %): entrada del algoritmo.
- **Validation/Test** (10-30 %): estimar el margen de generalización.

Después de evaluar, el modelo definitivo se puede reentrenar con el **dataset entero** usando los hiperparámetros elegidos.

**Sesgo pesimista:** el error baja con más datos de entrenamiento; como el modelo evaluado usó solo una parte, la estimación sale peor que la del modelo final (ejemplo de MNIST de Raschka).

**Estratificación:** en clasificación, mantener la misma proporción de clases en train y validación (`stratify=y`), sobre todo con clases minoritarias.

## El error de usar holdout para elegir modelos

Usar el mismo holdout para comparar modelos y quedarse con el mejor produce **sesgo optimista**: ya lo usaste para decidir, deja de ser independiente y su error subestima el real.

Solución: partir en tres.

$$
\text{Datos} = \underbrace{\text{Train} + \text{Val}}_{\text{Dev}} + \text{Test}
$$

- **Train:** entrenar cada candidato.
- **Val:** comparar candidatos y elegir hiperparámetros.
- **Test:** se usa **una sola vez**, al final.

> ⚠️ **Data leakage:** todo lo que se "aprende" de los datos (media y desvío del `StandardScaler`, vocabulario de un vectorizador, imputación de faltantes) se calcula **solo con train** y después se aplica a validación y test. Si no, información del test se filtra y la estimación sale optimista. Usar `Pipeline` en sklearn lo evita.

## Underfitting, best fit y overfitting

Al aumentar la complejidad:

- El error de entrenamiento baja siempre.
- El error de test baja (**underfitting**), toca un mínimo (**best fit**) y sube (**overfitting**).

Seleccionar modelos es encontrar ese mínimo.

## Costo esperado en $\mathcal{H}$

$h_T$ depende del $T$ que tocó; un solo split puede ser suerte. Para comparar sesgos inductivos ($\mathcal{H}$ vs $\mathcal{H}'$, p. ej. profundidad 4 vs 8) se promedia sobre varios splits:

$$
\text{Costo}(\mathcal{H}) = \mathbb{E}_{\text{varios splits }(T,V)}\left[\text{Costo}_V(h_T)\right]
$$

## Cross-validation (k-fold)

1. Partir el entrenamiento en $k$ folds del mismo tamaño (típicamente $k = 5$ o $10$).
2. Para cada $i = 1, \dots, k$:
   - Entrenar con todos los folds menos $F_i$: $h_i = \arg\min_{h \in \mathcal{H}} \text{Costo}_{T_i}(h)$.
   - Evaluar en el que quedó afuera: $C_i = \text{Costo}_{F_i}(h_i)$.
3. Promediar:

$$
\text{Costo}_{CV}(\mathcal{H}) = \frac{1}{k}\sum_{i=1}^{k} C_i
$$

Cada dato se valida una vez y se entrena $k-1$ veces. El desvío entre folds indica cuánta confianza tiene la estimación.

Ejemplo: $k = 5$ y 100 datos → folds de 20; 5 modelos entrenados con 80 datos, cada uno evaluado en sus 20.

- **LOOCV:** $k = N$. Casi sin sesgo pesimista, pero muy caro.
- **¿Qué $k$?** Chico = barato pero más sesgo pesimista; grande = caro. 5 o 10 es el equilibrio habitual.

**Flujo completo (sklearn):**

1. Separar un conjunto de **test** y no tocarlo.
2. Con el resto, hacer CV para cada combinación de hiperparámetros.
3. Elegir los mejores.
4. **Reentrenar** con todo el training.
5. Evaluar **una sola vez** en test.

```py
from sklearn.model_selection import train_test_split, cross_val_score, GridSearchCV
from sklearn.tree import DecisionTreeClassifier

X_train, X_test, y_train, y_test = train_test_split(
    X, y, test_size=0.2, stratify=y, random_state=42
)

# compare one candidate with 5-fold CV
scores = cross_val_score(DecisionTreeClassifier(max_depth=4), X_train, y_train, cv=5)
print(scores.mean(), scores.std())

# try several hyperparameters; refits on the whole training set at the end
search = GridSearchCV(DecisionTreeClassifier(), {"max_depth": [2, 4, 6, 8, None]}, cv=5)
search.fit(X_train, y_train)
print(search.best_params_)
print(search.score(X_test, y_test))   # use the test set only once
```

## Repeated holdout

Repetir muchas veces un holdout con particiones aleatorias y promediar. Reduce la dependencia de un split, pero los conjuntos de validación pueden solaparse y algunos datos pueden no validarse nunca.

## Resumen

| Técnica | Para qué sirve | Ojo con |
| --- | --- | --- |
| Holdout | Estimar generalización de un modelo | Sesgo pesimista; no usar para elegir |
| Train/Val/Test | Elegir modelo y estimar error final | Test se usa una sola vez |
| k-fold CV | Comparar $\mathcal{H}$ o hiperparámetros | Costo computacional ($k$ entrenamientos) |
| LOOCV | k-fold con $k = N$ | Muy caro con muchos datos |
| Repeated holdout | Estimación más estable | Splits solapados |

## Conexión con regularización

Elegir $\alpha$ en Ridge o Lasso es un problema de selección de modelos: cada $\alpha$ es un sesgo inductivo distinto, y la curva de LOOCV vs. $\alpha$ permite elegir el mejor. Lo mismo con la profundidad de un árbol.
