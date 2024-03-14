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
                    DataTable: {
                        Colums: dataColumns,
                        Params: customParams
                    }
                };
            },
        });
        app.mount('#app');
    }
}