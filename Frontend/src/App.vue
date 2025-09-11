<template>
  <div id="app" class="ruleta-container">
    <h1>El Juego de la Ruleta</h1>
    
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
          
          <input v-model.number="apuesta.numero" type="number" placeholder="Número (0-36)" min="0" max="36" />
        </div>
      </div>
      
      <button @click="girarRuleta">Girar la ruleta</button>
      
      <div v-if="resultado" class="resultado">
        <p>Número ganador: <span class="numero-ganador">{{ resultado.numeroGanador }}</span></p>
        <p>Color ganador: <span :class="resultado.colorGanador">{{ resultado.colorGanador }}</span></p>
        <p>Paridad ganadora: <span :class="resultado.paridadGanadora">{{ resultado.paridadGanadora }}</span></p>

        <p v-if="resultado.ganancia > 0" class="ganaste">
            <span v-if="apuesta.color && !apuesta.paridad && !apuesta.numero">
                ¡Ganaste ${{ resultado.ganancia - montoApuesta }} apostando al color!
            </span>
            <span v-else-if="apuesta.color && apuesta.paridad">
                ¡Ganaste ${{ resultado.ganancia - montoApuesta }} apostando a {{ apuesta.paridad }} {{ apuesta.color }}!
            </span>
            <span v-else-if="apuesta.numero">
                ¡Ganaste ${{ resultado.ganancia - montoApuesta }} apostando al número!
            </span>
        </p>
        <p v-else class="perdiste">Perdiste la apuesta.</p>
        <p>Tu nuevo saldo: ${{ resultado.saldoActual }}</p>
    </div>

      <button @click="guardarPartida" class="guardar-btn">Guardar partida</button>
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
      mensaje: ''
    };
  },
  methods: {
    // Nuevo método para reiniciar el juego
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
      // Si el usuario hace clic en el mismo botón, lo deselecciona
      if ((tipo === 'color' && this.apuesta.color === valor) ||
          (tipo === 'paridad' && this.apuesta.paridad === valor) ||
          (tipo === 'numero' && this.apuesta.numero === valor)) {
          
          if (tipo === 'color') this.apuesta.color = null;
          else if (tipo === 'paridad') this.apuesta.paridad = null;
          else if (tipo === 'numero') this.apuesta.numero = null;
      } else {
          // Reinicia solo la categoría que no corresponde a la nueva selección
          // Si el usuario selecciona un número, se reinicia color y paridad.
          if (tipo === 'numero') {
              this.apuesta.color = null;
              this.apuesta.paridad = null;
          } 
          // Si el usuario selecciona un color o paridad, se reinicia el número.
          else {
              this.apuesta.numero = null;
          }

          // Asigna el valor a la apuesta seleccionada
          if (tipo === 'color') {
              this.apuesta.color = valor;
          } else if (tipo === 'paridad') {
              this.apuesta.paridad = valor;
          } else if (tipo === 'numero') {
              this.apuesta.numero = valor;
          }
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
      } catch (error) {
        this.mensaje = error.response?.data || 'Error al cargar el jugador.';
      }
    },
    async girarRuleta() {
      if (!this.jugador.id || this.montoApuesta <= 0) {
        this.mensaje = 'Por favor, ingresa un monto de apuesta válido.';
        return;
      }
      
      const apuestaData = {
        jugadorId: this.jugador.id,
        cantidad: this.montoApuesta,
        apuestaColor: this.apuesta.color,
        apuestaNumero: this.apuesta.numero,
        apuestaParidad: this.apuesta.paridad,
      };

      try {
        const response = await axios.post('https://localhost:7181/api/ruleta/spin', apuestaData);
        this.resultado = response.data;
        this.jugador.saldo = response.data.saldoActual;
        this.mensaje = '¡Ruleta girada!';
      } catch (error) {
        this.mensaje = error.response?.data || 'Error al girar la ruleta.';
      }
    },
    async guardarPartida() {
      try {
        await axios.post('https://localhost:7181/api/jugador/guardar', {
          id: this.jugador.id,
          saldo: this.jugador.saldo
        });
        this.mensaje = '¡Partida guardada exitosamente!';

        // Llamada al método de reinicio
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
  max-width: 600px;
  margin: 50px auto;
  padding: 20px;
  border: 1px solid #ccc;
  border-radius: 10px;
  font-family: Arial, sans-serif;
  box-shadow: 0 4px 8px rgba(0, 0, 0, 0.1);
}
.inicio-juego, .juego-activo {
  text-align: center;
}
input, button {
  margin: 5px;
  padding: 8px;
  border-radius: 5px;
  border: 1px solid #ccc;
}
button {
  cursor: pointer;
  background-color: #4CAF50;
  color: white;
}
.apuesta-seccion {
  margin-top: 20px;
}
.opciones-apuesta button {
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
}
.ganaste { color: green; font-weight: bold; }
.perdiste { color: red; font-weight: bold; }
.rojo { color: red; font-weight: bold; }
.negro { color: black; font-weight: bold; }
.numero-ganador { font-size: 1.5em; }
</style>