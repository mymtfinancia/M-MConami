const { createApp } = Vue;
import '/assets/vendor/libs/datatables/datatables.js';
import '/assets/vendor/libs/moment/moment.js';
import '/assets/vendor/libs/moment/datetime.js';
import { DataTable } from '/js/vue-components.js';
import EditModal from './edit-modal.js';

export const App = {
    Run: function (dataColumns, customParams, onMounted) {
        const app = createApp({
            components: {
                DataTable,
                EditModal
            },
            data: function () {
                return {
                    DataTable: {
                        Colums: dataColumns,
                        Params: customParams
                    }
                };
            },
            mounted: onMounted
        });
        return app.mount('#app');
    }
}