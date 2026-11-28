# Ensembles

## ¿Qué es un ensemble?

Entrenar **varios modelos** $h_1, \dots, h_K$ y **combinarlos** en uno solo:

$$
h(x) = \Phi(h_1(x), \dots, h_K(x))
$$

$\Phi$ define cómo se combinan; puede ser **fija** (un promedio) o **aprendida**. La intuición es "la sabiduría de la multitud": muchos modelos que se equivocan de formas distintas, combinados, se equivocan menos.

## ¿Por qué combinar modelos? (Dietterich)

1. **Varianza estadística:** con pocos datos, un cambio chico en el entrenamiento genera un modelo muy distinto. Promediar estabiliza.
2. **Varianza computacional:** muchos algoritmos (los glotones, como los árboles) caen en **óptimos locales** distintos; combinarlos se acerca a la solución buena.
3. **Sesgo de representación:** la función real puede no estar al alcance de un solo modelo, pero sí de una combinación.

## Cómo se combinan

### Regresión

- **Promedio:** $h(x) = \frac{1}{K}\sum_k h_k(x)$
- **Suma pesada:** $h(x) = \sum_k w_k h_k(x)$

Si los modelos fueran **independientes**, el error del ensemble sería menor o igual al promedio de los errores individuales. En la práctica es difícil que lo sean.

Por la **navaja de Occam**, el promedio simple suele funcionar mejor que la suma pesada: no hay que buscar pesos, lo que puede sobreajustar.

**¿Cuánto baja la varianza?** Con modelos de varianza $\sigma^2$ y correlación $\rho$ entre pares:

$$
\text{Var}\left(\frac{1}{K}\sum_k h_k\right) = \rho\,\sigma^2 + \frac{1-\rho}{K}\,\sigma^2
$$

- Independientes ($\rho = 0$): baja a $\sigma^2 / K$.
- Idénticos ($\rho = 1$): queda $\sigma^2$, promediar no sirve.
- Agregar modelos solo achica el segundo término. El primero, $\rho\,\sigma^2$, **no baja con K**: solo baja si los modelos se parecen menos. Es la idea de Random Forest.

### Clasificación

- **Voto mayoritario:** gana la clase que eligen más modelos.
- **Voto pesado:** cada modelo vota con un peso $w_k$.
- **Soft-voting:** cada modelo da probabilidades por clase; se suman (ponderadas) y gana la mayor.

Si los clasificadores fueran independientes y cada uno acertara con $p > 0.5$, la exactitud del ensemble tendería a 1 al agregar modelos. En la práctica no pasa porque se parecen entre sí.

Ejemplo: 3 clasificadores independientes con $p = 0.7$. El voto acierta si aciertan al menos 2: $3 \cdot 0.7^2 \cdot 0.3 + 0.7^3 = 0.784$.

### Stacking ($\Phi$ aprendida)

Se **entrena** un meta-modelo (p. ej. una regresión logística) que recibe las predicciones $h_1(x), \dots, h_K(x)$ y aprende a combinarlas. Esas predicciones tienen que salir de datos que los modelos base no vieron (normalmente con cross-validation). Sirve sobre todo para combinar modelos de **tipos distintos**.

# Bagging (Bootstrap Aggregation)

**Idea:** promediar modelos **reduce la varianza**. Para conseguir $K$ modelos distintos con un solo dataset, se entrena el **mismo algoritmo** sobre $K$ **muestras bootstrap**.

**Algoritmo:**

1. Para $k = 1 \dots K$:
   - Sacar una muestra $B_k$ **con reemplazo**, normalmente de tamaño $N$ (algunos datos se repiten, otros quedan afuera).
   - Entrenar $h_k$ con $B_k$.
2. Combinar: promedio/suma pesada (regresión) o voto/soft-voting (clasificación).

**Cuándo sirve:** mejora mucho a algoritmos **inestables** (alta varianza), como los **árboles de decisión**. En modelos estables (regresión lineal) aporta poco.

## Datos out-of-bag (OOB)

Probabilidad de que un dato quede dentro de una muestra bootstrap:

$$
1 - (1 - 1/N)^N \approx 1 - 1/e \approx 0.632
$$

Cada modelo ve ~63 % de los datos; el ~37 % restante son sus datos **out-of-bag**. (No salir en una extracción tiene probabilidad $1 - 1/N$; en $N$ extracciones, $(1 - 1/N)^N \to 1/e$.)

**Error OOB:** estima el error de test **sin separar validación**:

1. Para cada dato $(x, y)$, tomar solo los modelos que **no** lo vieron.
2. Predecir $x$ con ellos y comparar con $y$.
3. Promediar sobre todos los datos.

Con $K$ grande es prácticamente equivalente a LOOCV, pero gratis.

## El problema de bagging

Todas las muestras salen del mismo dataset, así que los árboles quedan **correlacionados**: si hay un atributo muy fuerte, casi todos lo usan en la raíz. Promediar modelos correlacionados reduce poco la varianza.

# Árboles: por qué combinarlos

| Ventajas | Desventajas |
| --- | --- |
| Muy explicativos, fáciles de interpretar | Menor exactitud que otros modelos |
| Se pueden visualizar | **Alta varianza** |

Bagging y Random Forest buscan **bajar esa varianza** sin perder la capacidad de capturar relaciones complejas.

# Random Forest

**Bagging + atributos aleatorios.** Además de muestras bootstrap, cada división del árbol solo puede elegir entre un **subconjunto al azar de atributos**, normalmente $\sqrt{D}$ (en sklearn se sortea **en cada división**).

**¿Por qué ayuda?** Si un atributo fuerte no siempre está disponible, los árboles usan otros, quedan **decorrelacionados** y el promedio reduce más la varianza: **generaliza mejor que bagging**.

**Ejemplo de clase (Heart dataset):** 303 pacientes, 13 atributos. El error de test de Random Forest queda por debajo del de bagging, y ambos muy por debajo de un árbol solo. El error OOB sigue de cerca al de test.

## Importancia de variables

La importancia de un atributo es **cuánto reduce la impureza en promedio** en los nodos donde se usa (Gini/entropía o MSE), ponderado por cuántos datos pasan por el nodo y **promediado sobre todos los árboles**. Recupera algo de interpretabilidad.

Ojo: tiende a favorecer atributos con muchos valores distintos. Alternativa más confiable: **importancia por permutación** (mezclar un atributo en validación y medir cuánto empeora el modelo).

## Hiperparámetros (sklearn)

| Hiperparámetro | Qué controla |
| --- | --- |
| `n_estimators` | Cantidad de árboles. Más árboles no sobreajusta, solo cuesta más tiempo. |
| `max_features` | Atributos sorteados por división (`"sqrt"` por defecto en clasificación). Con todos es bagging. |
| `max_depth`, `min_samples_leaf` | Complejidad de cada árbol (normalmente se dejan profundos). |
| `oob_score=True` | Calcula el error OOB. |

```py
from sklearn.ensemble import RandomForestClassifier

rf = RandomForestClassifier(n_estimators=500, max_features="sqrt", oob_score=True, random_state=42)
rf.fit(X_train, y_train)
print(rf.oob_score_)               # OOB accuracy, an estimate of test accuracy
print(rf.feature_importances_)     # impurity-based importance
```

# Boosting

**Idea:** entrenar los modelos **en secuencia**, cada uno **corrigiendo los errores del anterior**.

- Apunta a **reducir el sesgo** de modelos simples (**aprendices débiles**), como árboles de profundidad 1 (*stumps*).
- El dataset de cada ronda se obtiene **modificando el anterior** según los errores del último modelo.
- Predicción final: **suma o voto ponderado**, $h(x) = \sum_k \alpha_k h_k(x)$.
  - En **AdaBoost**, $\alpha_k$ es el **voto** (confianza) de cada modelo.
  - En **Gradient Boosting**, $\alpha_k = \lambda$ es una constante (**learning rate** o *shrinkage*).

## AdaBoost

Primera implementación exitosa de boosting (1995). Etiquetas $-1/+1$, usa solo la predicción final de cada clasificador débil:

$$
A(x) = \text{signo}\left(\sum_k \alpha_k A_k(x)\right)
$$

Los datos **mal clasificados ganan peso**, así el siguiente modelo se enfoca en ellos. Cada modelo vota con $\alpha_k$: **menos error, más voto**.

**Algoritmo:**

1. Pesos iguales: $w_i = 1/N$.
2. Para $k = 1 \dots K$:
   - Normalizar los pesos para que sumen 1.
   - Entrenar $A_k$ con los datos ponderados.
   - Error ponderado: $\varepsilon_k$ = suma de los pesos de los datos mal clasificados.
   - Voto: $\alpha_k = \frac{1}{2}\ln\frac{1 - \varepsilon_k}{\varepsilon_k}$ (si $\varepsilon_k$ es chico, $\alpha_k$ es grande).
   - Actualizar: aciertos × $e^{-\alpha_k}$ (bajan), errores × $e^{\alpha_k}$ (suben).
3. Devolver $\text{signo}(\sum_k \alpha_k A_k(x))$.

**Ejemplo de clase (Freund y Schapire):** tres stumps (dos líneas verticales y una horizontal) con votos 0.42, 0.65 y 0.92. La combinación da una frontera **no lineal**, aunque cada stump sea una sola recta.

## Gradient Boosting

Cada árbol nuevo aprende a predecir los **residuos** (lo que le falta al modelo actual) y se suma multiplicado por un **learning rate $\lambda$** chico.

**Algoritmo (regresión, pérdida cuadrática):**

1. Empezar con $h(x) = \bar y$.
2. Repetir $K$ veces:
   - Residuos: $r_i = y_i - h(x_i)$ (son el gradiente negativo de la pérdida, de ahí el nombre).
   - Entrenar un árbol $A$ que prediga los residuos a partir de $x$.
   - Actualizar: $h(x) \leftarrow h(x) + \lambda A(x)$.
3. Devolver $h$.

**Ejemplo de clase:** predecir el peso a partir de sexo, altura y mano.

| Sexo | Altura | Peso | Residuo ronda 1 | Residuo ronda 2 |
| --- | --- | --- | --- | --- |
| M | 179 | 75 | 8.3 | 6.5 |
| M | 163 | 59 | −7.7 | −6.8 |
| F | 163 | 53 | −13.7 | −12.8 |
| M | 175 | 94 | 27.3 | 25.5 |
| F | 170 | 57 | −9.7 | −8.8 |
| F | 154 | 62 | −4.7 | −3.8 |

- **Ronda 1:** $h(x) = 66.7$ (el promedio). Residuos = peso − 66.7.
- **Ronda 2:** árbol sobre los residuos que divide por altura < 172.5, sumado con $\lambda = 0.1$. Altos (residuos 8.3 y 27.3, promedio 17.8) → se les suma 1.78. Bajos (promedio −8.95) → se les resta 0.895. El primero pasa de 66.7 a 68.5 y su residuo de 8.3 a 6.5.
- Con $\lambda$ chico se avanza **de a poco** y se evita el sobreajuste, a cambio de más rondas.

**Hiperparámetros clave:** `n_estimators` (K), `learning_rate` ($\lambda$) y `max_depth`. K y $\lambda$ van juntos. A diferencia de Random Forest, **demasiados árboles sí sobreajustan**: K se elige con validación o early stopping.

En la práctica se usan **XGBoost**, **LightGBM** o `HistGradientBoostingClassifier`, de los mejores modelos para datos tabulares.

```py
from sklearn.ensemble import GradientBoostingRegressor, AdaBoostClassifier

gb = GradientBoostingRegressor(n_estimators=300, learning_rate=0.05, max_depth=2)
gb.fit(X_train, y_train)

ada = AdaBoostClassifier(n_estimators=100)   # default base learner: decision stump
ada.fit(X_train, y_train)
```

## Boosting vs Random Forest

En el ejemplo de clase (expresión génica), boosting con stumps (profundidad 1 y 2, $\lambda = 0.01$) supera levemente a Random Forest, sin diferencia significativa. Un solo árbol tiene 24 % de error.

# Comparación final

|  | Bagging | Random Forest | Boosting |
| --- | --- | --- | --- |
| Entrenamiento | Paralelo, bootstrap | Paralelo, bootstrap + atributos al azar | **Secuencial**, corrigiendo errores |
| Reduce | Varianza | Varianza (más que bagging) | **Sesgo** (y algo de varianza) |
| Modelo base | Árboles profundos | Árboles profundos | Árboles poco profundos (stumps) |
| Combinación | Promedio / voto | Promedio / voto | Suma ponderada ($\alpha_k$ o $\lambda$) |
| Overfitting al agregar modelos | Bajo | Bajo | Puede sobreajustar si no se controlan $\lambda$ y K |

> 💡 **Para recordar:** bagging y Random Forest combinan modelos **complejos e independientes** para bajar la **varianza**. Boosting combina modelos **simples en secuencia** para bajar el **sesgo**.
