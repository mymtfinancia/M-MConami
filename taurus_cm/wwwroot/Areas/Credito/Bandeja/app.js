const { createApp } = Vue;
import '/assets/vendor/libs/datatables/datatables.js';
import '/assets/vendor/libs/moment/moment.js';
import '/assets/vendor/libs/moment/datetime.js';
import { DataTable } from '/js/vue-components.js';


export const App = {
    Run: function (dataColumns, customParams) {
        const app = createApp({
            components: {
                DataTable
            },
            data: function () {
                return {
                    filtroSucursal: 0,
                    totalSum : 0,
                    DataTable: {
                        Colums: dataColumns,
                        Params: customParams
                    }
                };
            },
            mounted() {
                const table = this.$el.querySelector('table');

                // Esperamos a que DataTable esté listo
                $(table).on('xhr.dt', (e, settings, json) => {
                    if (json && json.totalSum !== undefined) {
                        // Actualiza el valor dentro de Vue
                        this.actualizarTotal(json.totalSum);
                    }
                });
            },
            watch: {
                filtroSucursal(newVal) {
                    this.$nextTick(() => {
                        const table = this.$el.querySelector('table');
                        if ($.fn.DataTable.isDataTable(table)) {
                            $(table).DataTable().ajax.reload();
                        }
                    });
                }
            },methods: {
                actualizarTotal(valor) {
                    this.totalSum = valor.toLocaleString('en-US', {
                        minimumFractionDigits: 2,
                        maximumFractionDigits: 2
                    });
                }
            }
        });
        app.mount('#app');
    }
}