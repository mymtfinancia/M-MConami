const { ref } = Vue;
import { TomSelectAjax } from '/js/vue-components.js'

const template = `<div class="modal fade" id="catalog-modal">
        <div class="modal-dialog">
          <form class="modal-content" v-on:submit.prevent="sendData">
            <div class="modal-header">
              <h5 class="modal-title">
                {{name}}<br>
                <small v-if="data.id" class="text-muted">Editar elemento del catalogo</small>
                <small v-else class="text-muted">Añadir elemento al catalogo</small>
              </h5>
              <button type="button" class="close" data-dismiss="modal" aria-label="Close">&times;</button>
            </div>
            <div class="modal-body">
              <div class="form-row">
                <div class="form-group col">
                  <label class="form-label">Fecha</label>
                  <input type="date" class="form-control" v-model="data.fechaFeriado" required>
                </div>
              </div>
              <div class="form-row">
                <div class="form-group col">
                  <label class="form-label">Sucursal</label>
                  <tom-select-ajax v-once source-url="/core/catalog/sucursales" label-field="nombre" :search-field="['nombre']"
                                                         v-model="data.idSucursal" placeholder="Selecciona una sucursal"
                                                         required />
                </div>
              </div>
              <div class="form-row">
                <div class="form-group col mb-0">
                  <label class="form-label">Descripción</label>
                  <textarea class="form-control" rows="4" v-model="data.comentario"></textarea>
                </div>
              </div>
            </div>
            <div class="modal-footer">
              <button type="reset" class="btn btn-default" data-dismiss="modal" :disabled="loading">Cancelar</button>
              <button type="submit" class="btn btn-primary" :disabled="loading">{{data.id ? "Guardar" : "Añadir"}}</button>
            </div>
          </form>
        </div>
      </div>`;

export default {
    template: template,
    components: { TomSelectAjax },
    emits: ['showModal'],
    props: { name: String, target: String },
    setup(props) {
        const data = ref({});
        const loading = ref(false);

        function showModal(item = {}) {
            data.value = { ...item };
            $(this.$el).modal();
        }

        function sendData(ev) {
            loading.value = true;

            fetch(props.target, {
                method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(data.value)
            })
                .then(response => response.json())
                .then(json => {
                    if (json.success) {
                        toastr.success("Guardado correctamente.");
                        setTimeout(() => location.reload(), 1000);
                    }
                    else {
                        loading.value = false;
                        toastr.warning(json.message ? json.message : "No fue posible guardar.");
                    }
                }).catch(error => {
                    console.log(error);
                    loading.value = false;
                    toastr.error("Ha ocurrido un error al guardar");
                });
        }

        return {
            data,
            loading,
            showModal,
            sendData
        }
    }
};