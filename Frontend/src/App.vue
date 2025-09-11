<template>
  <div id="app" class="ruleta-container">
    <div class="main-layout">
      <!-- Sección de la Ruleta (izquierda) -->
      <div class="ruleta-seccion">
        <h1>El Juego de la Ruleta</h1>
        <div class="ruleta-interactiva">
          <div class="wheel-container">
            <canvas id="rouletteCanvas" width="300" height="300"></canvas>
            <!-- El puntero se dibuja con CSS en la parte superior -->
            <div class="pointer"></div>
          </div>
        </div>
      </div>
      
      <!-- Sección de Controles y Contenido (derecha) -->
      <div class="contenido-seccion">
        <div v-if="!jugador.id" class="inicio-juego">
          <h2>Iniciar Juego</h2>
          <input v-model="nombreJugador" placeholder="Ingresa tu nombre" />
          <button @click="registrarJugador">Empezar con $1000</button>
          <button @click="cargarJugador">Continuar partida</button>
          <p v-if="mensaje">{{ mensaje }}</p>
        </div>
        
        <div v-else class="juego-activo">
          <h2>¡Bienvenido, {{ jugador.nombre }}!</h2>
          <p>Saldo actual: ${{ jugador.saldo }}</p>

          <div class="apuesta-seccion">
            <h3>Haz tu apuesta</h3>
            <input v-model.number="montoApuesta" type="number" placeholder="Monto de la apuesta" />
            
            <div class="opciones-apuesta">
              <button @click="apostarPor('color', 'rojo')" :class="{ 'rojo-btn': true, 'activo': apuesta.color === 'rojo' }">Rojo</button>
              <button @click="apostarPor('color', 'negro')" :class="{ 'negro-btn': true, 'activo': apuesta.color === 'negro' }">Negro</button>
              
              <button @click="apostarPor('paridad', 'par')" :class="{ 'activo': apuesta.paridad === 'par' }">Par</button>
              <button @click="apostarPor('paridad', 'impar')" :class="{ 'activo': apuesta.paridad === 'impar' }">Impar</button>
              
              <!-- El campo de número ahora tiene un evento @input para manejar su lógica de apuesta -->
              <input v-model.number="apuesta.numero" type="number" placeholder="Número (0-36)" min="0" max="36" @input="handleNumberInput" />
            </div>
          </div>
          
          <button @click="girarRuleta" :disabled="ruleta.isSpinning">Girar la ruleta</button>
          
          <div v-if="resultado" class="resultado">
            <p>Número ganador: <span class="numero-ganador">{{ resultado.numeroGanador }}</span></p>
            <p>Color ganador: <span :class="resultado.colorGanador">{{ resultado.colorGanador }}</span></p>
            <p v-if="resultado.paridadGanadora !== 'N/A'">Paridad ganadora: <span :class="resultado.paridadGanadora">{{ resultado.paridadGanadora }}</span></p>

            <p v-if="resultado.ganancia > 0" class="ganaste">
              <span v-if="apuesta.numero !== null && apuesta.color !== null">
                ¡Ganaste ${{ resultado.ganancia }} apostando al número {{ apuesta.numero }} y al color {{ apuesta.color }}!
              </span>
              <span v-else-if="apuesta.numero !== null">
                ¡Ganaste ${{ resultado.ganancia }} apostando al número {{ apuesta.numero }}!
              </span>
              <span v-else-if="apuesta.paridad !== null && apuesta.color !== null">
                ¡Ganaste ${{ resultado.ganancia }} apostando a los {{ apuesta.paridad }} y al color {{ apuesta.color }}!
              </span>
              <span v-else-if="apuesta.paridad !== null">
                ¡Ganaste ${{ resultado.ganancia }} apostando a los {{ apuesta.paridad }}!
              </span>
              <span v-else-if="apuesta.color !== null">
                ¡Ganaste ${{ resultado.ganancia }} apostando al color {{ apuesta.color }}!
              </span>
            </p>
            <p v-else class="perdiste">Perdiste la apuesta.</p>
            <p>Tu nuevo saldo: ${{ resultado.saldoActual }}</p>
          </div>

          <p v-if="mensaje">{{ mensaje }}</p>
          <button @click="guardarPartida" class="guardar-btn">Guardar partida</button>
        </div>
      </div>
    </div>
  </div>
</template>

<script>
import axios from 'axios';

export default {
  data() {
    return {
      nombreJugador: '',
      jugador: {
        id: null,
        nombre: '',
        saldo: 0
      },
      montoApuesta: 0,
      apuesta: {
        color: null,
        numero: null,
        paridad: null
      },
      resultado: null,
      mensaje: '',
      // Datos para la ruleta dinámica
      ruleta: {
        canvas: null,
        ctx: null,
        isSpinning: false,
        segments: [],
        startAngle: 0,
        spinSpeed: 0,
        friction: 0.998,
        spinTimer: null,
        resultNumber: null,
      },
    };
  },
  mounted() {
    // Si ya hay un jugador cargado, inicializa la ruleta al montar el componente
    if (this.jugador.id) {
      this.iniciarRuleta();
    }
  },
  methods: {
    iniciarRuleta() {
      const canvas = document.getElementById('rouletteCanvas');
      if (!canvas) {
        console.error('El elemento canvas no se ha encontrado.');
        return;
      }
      this.ruleta.canvas = canvas;
      this.ruleta.ctx = canvas.getContext('2d');
      this.ruleta.segments = this.getSegmentosRuleta();
      this.drawWheel();
    },
    getSegmentosRuleta() {
      // Definir los 37 segmentos de la ruleta (0-36) con sus colores
      // La lista se ha reordenado para que la rotación coincida con la visual
      const segments = [
        { number: 0, color: '#279038', textColor: 'white' },
        { number: 32, color: '#e50914', textColor: 'white' }, { number: 15, color: '#1a1a1a', textColor: 'white' }, { number: 19, color: '#e50914', textColor: 'white' }, { number: 4, color: '#1a1a1a', textColor: 'white' },
        { number: 21, color: '#e50914', textColor: 'white' }, { number: 2, color: '#1a1a1a', textColor: 'white' }, { number: 25, color: '#e50914', textColor: 'white' }, { number: 17, color: '#1a1a1a', textColor: 'white' },
        { number: 34, color: '#e50914', textColor: 'white' }, { number: 6, color: '#1a1a1a', textColor: 'white' }, { number: 27, color: '#e50914', textColor: 'white' }, { number: 13, color: '#1a1a1a', textColor: 'white' },
        { number: 36, color: '#e50914', textColor: 'white' }, { number: 11, color: '#1a1a1a', textColor: 'white' }, { number: 30, color: '#e50914', textColor: 'white' }, { number: 8, color: '#1a1a1a', textColor: 'white' },
        { number: 23, color: '#e50914', textColor: 'white' }, { number: 10, color: '#1a1a1a', textColor: 'white' }, { number: 5, color: '#e50914', textColor: 'white' }, { number: 24, color: '#1a1a1a', textColor: 'white' },
        { number: 16, color: '#e50914', textColor: 'white' }, { number: 33, color: '#1a1a1a', textColor: 'white' }, { number: 1, color: '#e50914', textColor: 'white' }, { number: 20, color: '#1a1a1a', textColor: 'white' },
        { number: 14, color: '#e50914', textColor: 'white' }, { number: 31, color: '#1a1a1a', textColor: 'white' }, { number: 9, color: '#e50914', textColor: 'white' }, { number: 22, color: '#1a1a1a', textColor: 'white' },
        { number: 18, color: '#e50914', textColor: 'white' }, { number: 29, color: '#1a1a1a', textColor: 'white' }, { number: 7, color: '#e50914', textColor: 'white' }, { number: 28, color: '#1a1a1a', textColor: 'white' },
        { number: 12, color: '#e50914', textColor: 'white' }, { number: 35, color: '#1a1a1a', textColor: 'white' }, { number: 3, color: '#e50914', textColor: 'white' }, { number: 26, color: '#1a1a1a', textColor: 'white' }
      ];
      return segments;
    },
    drawWheel() {
      const { canvas, ctx, segments, startAngle } = this.ruleta;
      const totalSegments = segments.length;
      const arc = (Math.PI * 2) / totalSegments;
      const radius = canvas.width / 2;

      ctx.clearRect(0, 0, canvas.width, canvas.height);

      segments.forEach((segment, i) => {
        const angle = startAngle + i * arc;
        const endAngle = angle + arc;

        // Draw the segment arc
        ctx.beginPath();
        ctx.fillStyle = segment.color;
        ctx.moveTo(radius, radius);
        ctx.arc(radius, radius, radius, angle, endAngle);
        ctx.closePath();
        ctx.fill();

        // Draw the numbers
        ctx.save();
        ctx.fillStyle = segment.textColor;
        ctx.font = '14px Arial'; // Tamaño de fuente más pequeño para los números
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';

        // Calculate the position for the text
        const textRadius = radius * 0.75; // Adjust this value to place numbers closer or further from the center
        const textAngle = angle + arc / 2;
        const x = radius + textRadius * Math.cos(textAngle);
        const y = radius + textRadius * Math.sin(textAngle);

        // Rotate the text
        ctx.translate(x, y);
        ctx.rotate(textAngle + Math.PI / 2); // Orient the text vertically
        ctx.fillText(segment.number, 0, 0);
        ctx.restore();
      });
    },
    spinToNumber(winningNumber, duration) {
      return new Promise(resolve => {
        const { segments } = this.ruleta;
        const totalSegments = segments.length;
        const arc = (Math.PI * 2) / totalSegments;
        
        // El puntero está fijo en la parte superior del canvas, que corresponde a -PI/2.
        const pointerAngle = -Math.PI / 2;
        
        // Encontrar el índice del número ganador
        const winningIndex = segments.findIndex(s => s.number === winningNumber);
        
        if (winningIndex === -1) {
            console.error("Número ganador no encontrado en la ruleta.");
            resolve();
            return;
        }

        // Calcular la posición del segmento ganador
        const winningSegmentAngle = winningIndex * arc;
        
        // Calcular el ángulo final para que el puntero se detenga en el centro del segmento.
        let targetAngle = pointerAngle - (winningSegmentAngle + arc / 2);
        
        // Asegurarse de que el ángulo final esté en el rango de 0 a 2*PI para consistencia.
        targetAngle = (targetAngle % (Math.PI * 2) + Math.PI * 2) % (Math.PI * 2);

        // Calcular las revoluciones adicionales para un efecto de "giro"
        const revolutions = 5; 
        
        // **CORRECCIÓN:** Calcular la diferencia de ángulo desde el ángulo de inicio actual hasta el objetivo,
        // asegurando que siempre sea un valor positivo de 0 a 2*PI, y luego añadir las revoluciones.
        let angleDifference = (targetAngle - (this.ruleta.startAngle % (Math.PI * 2)));
        if (angleDifference < 0) {
            angleDifference += Math.PI * 2;
        }
        
        const totalAngleToSpin = revolutions * (Math.PI * 2) + angleDifference;

        const startAngleBeforeSpin = this.ruleta.startAngle;
        let startTime = null;

        const animateSpin = (timestamp) => {
          if (!startTime) startTime = timestamp;
          const elapsed = timestamp - startTime;
          const progress = Math.min(elapsed / duration, 1);
          
          // Función de easing para una desaceleración suave (easeOutQuad)
          const easedProgress = 1 - (1 - progress) * (1 - progress);
          
          // Calcular el ángulo de rotación basado en el progreso
          this.ruleta.startAngle = startAngleBeforeSpin + totalAngleToSpin * easedProgress;
          this.drawWheel();

          if (progress < 1) {
            this.ruleta.spinTimer = requestAnimationFrame(animateSpin);
          } else {
            this.ruleta.isSpinning = false;
            resolve();
          }
        };
        this.ruleta.spinTimer = requestAnimationFrame(animateSpin);
      });
    },
    resetearJuego() {
      this.jugador.id = null;
      this.jugador.nombre = '';
      this.jugador.saldo = 0;
      this.resultado = null;
      this.nombreJugador = '';
      this.montoApuesta = 0;
      this.apuesta = { color: null, numero: null, paridad: null };
    },
    apostarPor(tipo, valor) {
      if (this.ruleta.isSpinning) return;
      
      const isSelected = (tipo === 'color' && this.apuesta.color === valor) ||
                         (tipo === 'paridad' && this.apuesta.paridad === valor);

      if (isSelected) {
        // Si el usuario hace clic en el mismo botón, lo deselecciona
        if (tipo === 'color') this.apuesta.color = null;
        else if (tipo === 'paridad') this.apuesta.paridad = null;
      } else {
        // Si el usuario selecciona paridad, deseleccionamos el número
        if (tipo === 'paridad') {
          this.apuesta.numero = null;
        }
        
        // Asigna el valor a la apuesta seleccionada
        if (tipo === 'color') {
          this.apuesta.color = valor;
        } else if (tipo === 'paridad') {
          this.apuesta.paridad = valor;
        }
      }
    },
    handleNumberInput() {
      if (this.ruleta.isSpinning) return;
      // Si el usuario ingresa un número, deseleccionamos la apuesta de paridad
      if (this.apuesta.numero !== null && !isNaN(this.apuesta.numero)) {
        this.apuesta.paridad = null;
      }
    },
    async registrarJugador() {
      try {
        const response = await axios.post('https://localhost:7181/api/jugador/registrar', {
          nombre: this.nombreJugador,
        });
        this.jugador.id = response.data.id;
        this.jugador.nombre = response.data.nombre;
        this.jugador.saldo = response.data.saldo;
        this.mensaje = '¡Jugador registrado! ¡A jugar!';
        // Espera a que Vue actualice el DOM antes de inicializar la ruleta
        this.$nextTick(() => {
          this.iniciarRuleta();
        });
      } catch (error) {
        this.mensaje = error.response?.data || 'Error al registrar el jugador.';
      }
    },
    async cargarJugador() {
      try {
        const response = await axios.get(`https://localhost:7181/api/jugador/cargar/${this.nombreJugador}`);
        this.jugador.id = response.data.id;
        this.jugador.nombre = response.data.nombre;
        this.jugador.saldo = response.data.saldo;
        this.mensaje = '¡Partida cargada exitosamente!';
        // Espera a que Vue actualice el DOM antes de inicializar la ruleta
        this.$nextTick(() => {
          this.iniciarRuleta();
        });
      } catch (error) {
        this.mensaje = error.response?.data || 'Error al cargar el jugador.';
      }
    },
    async girarRuleta() {
      if (this.ruleta.isSpinning) {
        this.mensaje = "La ruleta ya está girando.";
        return;
      }
      
      if (!this.jugador.id || this.montoApuesta <= 0) {
        this.mensaje = 'Por favor, ingresa un monto de apuesta válido.';
        return;
      }
      
      this.mensaje = "Girando...";
      this.ruleta.isSpinning = true;

      const apuestaData = {
        jugadorId: this.jugador.id,
        cantidad: this.montoApuesta,
        apuestaColor: this.apuesta.color,
        apuestaNumero: this.apuesta.numero,
        apuestaParidad: this.apuesta.paridad,
      };

      try {
        const response = await axios.post('https://localhost:7181/api/ruleta/spin', apuestaData);
        const numeroGanador = response.data.numeroGanador;

        await this.spinToNumber(numeroGanador, 7000); // 7000 ms = 7 segundos
        
        this.resultado = response.data;
        this.jugador.saldo = response.data.saldoActual;
        this.mensaje = '¡La ruleta ha parado!';

      } catch (error) {
        this.mensaje = error.response?.data || 'Error al girar la ruleta.';
        this.ruleta.isSpinning = false;
      }
    },
    async guardarPartida() {
      try {
        await axios.post('https://localhost:7181/api/jugador/guardar', {
          id: this.jugador.id,
          saldo: this.jugador.saldo
        });
        this.mensaje = '¡Partida guardada exitosamente!';
        
        this.resetearJuego();

      } catch (error) {
        this.mensaje = error.response?.data || 'Error al guardar la partida.';
      }
    }
  }
};
</script>

<style scoped>
.ruleta-container {
  height: 100vh;
  display: flex;
  flex-direction: column;
  justify-content: center;
  align-items: center;
  font-family: Arial, sans-serif;
  padding: 20px;
}
.main-layout {
  display: flex;
  width: 100%;
  height: 100%;
  justify-content: center;
  align-items: center;
  gap: 20px;
}
.ruleta-seccion {
  flex: 1;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  min-width: 350px; /* Evita que la ruleta se haga demasiado pequeña */
}
.contenido-seccion {
  flex: 1;
  display: flex;
  flex-direction: column;
  justify-content: center;
  align-items: center;
  text-align: center;
  padding: 20px;
}
.inicio-juego, .juego-activo {
  width: 100%;
}
input, button {
  margin: 5px;
  padding: 8px;
  border-radius: 5px;
  border: 1px solid #ccc;
  /* width: 100%; */
  box-sizing: border-box;
}
button {
  cursor: pointer;
  background-color: #4CAF50;
  color: white;
}
button:disabled {
  cursor: not-allowed;
  opacity: 0.6;
}
.apuesta-seccion {
  margin-top: 20px;
}
.opciones-apuesta {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 10px;
}
.opciones-apuesta button {
  width: auto;
  min-width: 80px;
  background-color: #f0f0f0;
  color: black;
}
.opciones-apuesta .activo {
  border: 2px solid #007bff;
  background-color: #d1e7ff;
}
.rojo-btn { background-color: red !important; color: white !important; }
.negro-btn { background-color: black !important; color: white !important; }
.resultado {
  margin-top: 20px;
  padding: 15px;
  border: 1px solid #eee;
  border-radius: 8px;
  background-color: #f9f9f9;
}
.ganaste { color: green; font-weight: bold; }
.perdiste { color: red; font-weight: bold; }
.rojo { color: red; font-weight: bold; }
.negro { color: black; font-weight: bold; }
.numero-ganador { font-size: 1.5em; }

/* Estilos para la ruleta dinámica */
.ruleta-interactiva {
  display: flex;
  justify-content: center;
  align-items: center;
  margin-top: 20px;
}
.wheel-container {
  position: relative;
  width: 300px;
  height: 300px;
  border-radius: 50%;
  overflow: hidden;
  box-shadow: 0 0 20px rgba(0, 0, 0, 0.5);
  background-color: #333;
}
canvas {
  display: block;
}
.pointer {
  position: absolute;
  top: 0;
  left: 50%;
  transform: translateX(-50%);
  width: 0;
  height: 0;
  border-left: 10px solid transparent;
  border-right: 10px solid transparent;
  border-top: 20px solid #fff;
  z-index: 10;
}
</style>