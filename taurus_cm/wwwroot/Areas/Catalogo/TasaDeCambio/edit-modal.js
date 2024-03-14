const { ref } = Vue;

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
                  <input type="text" class="form-control" v-model="data.fecha" disabled>
                </div>
              </div>
              <div class="form-row">
                <div class="form-group col mb-0">
                  <label class="form-label">Valor de la tasa</label>
                  <input type="number" class="form-control" step="0.0001" min="0.0001" v-model="data.valor" required/>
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
    emits: ['showModal'],
    props: { name: String, target: String },
    setup(props) {
        const data = ref({});
        const loading = ref(false);

        function showModal(item = {}) {
            data.value = { ...item, fecha: new Date().toLocaleDateString() };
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
                        toastr.warning("No fue posible guardar.");
                    }
                }).catch(error => {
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