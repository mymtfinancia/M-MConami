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
                    DataTable: {
                        Colums: dataColumns,
                        Params: customParams
                    }
                };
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
            }
        });
        app.mount('#app');
    }
}