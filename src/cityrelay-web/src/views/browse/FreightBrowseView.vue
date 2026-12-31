<template>
  <div class="page-container">
    <div class="page-card">
      <div class="page-header">
        <h3>货源浏览</h3>
      </div>

      <el-form :inline="true" @submit.prevent>
        <el-form-item label="起点省">
          <el-input v-model="filters.originProvinceCode" placeholder="省编码" clearable style="width: 120px" />
        </el-form-item>
        <el-form-item label="起点市">
          <el-input v-model="filters.originCityCode" placeholder="市编码" clearable style="width: 120px" />
        </el-form-item>
        <el-form-item label="终点省">
          <el-input v-model="filters.destinationProvinceCode" placeholder="省编码" clearable style="width: 120px" />
        </el-form-item>
        <el-form-item label="终点市">
          <el-input v-model="filters.destinationCityCode" placeholder="市编码" clearable style="width: 120px" />
        </el-form-item>
        <el-form-item>
          <el-button type="primary" :loading="loading" @click="search">查询</el-button>
          <el-button @click="resetFilters">重置</el-button>
        </el-form-item>
      </el-form>

      <el-table v-loading="loading" :data="freights" border>
        <el-table-column prop="freightNo" label="货源编号" width="150" />
        <el-table-column label="货源标题" min-width="180" show-overflow-tooltip>
          <template #default="{ row }">
            <el-tag v-if="row.isAssignedDriver" type="warning" size="small" style="margin-right: 6px">
              指定我
            </el-tag>
            {{ row.freightTitle }}
          </template>
        </el-table-column>
        <el-table-column prop="cargoName" label="货物名称" width="120" show-overflow-tooltip />
        <el-table-column label="起点" width="140">
          <template #default="{ row }">{{ row.originProvinceCode }} / {{ row.originCityCode }}</template>
        </el-table-column>
        <el-table-column label="终点" width="140">
          <template #default="{ row }">
            {{ row.destinationProvinceCode }} / {{ row.destinationCityCode }}
          </template>
        </el-table-column>
        <el-table-column label="装货时间" width="110">
          <template #default="{ row }">
            {{ labelOf(FreightLoadingTimeTypeLabels, row.loadingTimeType) }}
          </template>
        </el-table-column>
        <el-table-column label="定价" width="120">
          <template #default="{ row }">
            {{ labelOf(FreightPricingTypeLabels, row.pricingType) }}
          </template>
        </el-table-column>
        <el-table-column label="预期价格" width="120">
          <template #default="{ row }">{{ formatMoney(row.expectedPrice, row.currencyCode) }}</template>
        </el-table-column>
        <el-table-column label="操作" width="120" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click="router.push(`/browse/${row.id}`)">查看详情</el-button>
          </template>
        </el-table-column>
      </el-table>

      <div class="pagination-bar">
        <el-pagination
          v-model:current-page="pageIndex"
          v-model:page-size="pageSize"
          :total="total"
          :page-sizes="[10, 20, 50]"
          layout="total, sizes, prev, pager, next"
          @current-change="load"
          @size-change="onSizeChange"
        />
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { browseFreightsApi } from '@/api'
import type { FreightListItemDto } from '@/types/models'
import {
  FreightLoadingTimeTypeLabels,
  FreightPricingTypeLabels,
  labelOf
} from '@/types/enums'
import { formatMoney } from '@/utils/format'

const router = useRouter()

const loading = ref(false)
const freights = ref<FreightListItemDto[]>([])
const pageIndex = ref(1)
const pageSize = ref(20)
const total = ref(0)

const filters = reactive({
  originProvinceCode: '',
  originCityCode: '',
  destinationProvinceCode: '',
  destinationCityCode: ''
})

onMounted(load)

async function load(): Promise<void> {
  loading.value = true
  try {
    const result = await browseFreightsApi({
      originProvinceCode: filters.originProvinceCode.trim() || undefined,
      originCityCode: filters.originCityCode.trim() || undefined,
      destinationProvinceCode: filters.destinationProvinceCode.trim() || undefined,
      destinationCityCode: filters.destinationCityCode.trim() || undefined,
      pageIndex: pageIndex.value,
      pageSize: pageSize.value
    })
    freights.value = result.items
    total.value = result.totalCount
  } catch {
    freights.value = []
  } finally {
    loading.value = false
  }
}

function search(): void {
  pageIndex.value = 1
  void load()
}

function resetFilters(): void {
  filters.originProvinceCode = ''
  filters.originCityCode = ''
  filters.destinationProvinceCode = ''
  filters.destinationCityCode = ''
  pageIndex.value = 1
  void load()
}

function onSizeChange(): void {
  pageIndex.value = 1
  void load()
}
</script>
